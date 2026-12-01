// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #52, Epic #3 FR-4.2 / AC-9) - LlmGatewayBase, the shared LLM transport.
//
//   ExecuteWithRetryAsync(send, parse, operationName, redactedSecret, ct)
//     * 2xx                                   → parse(response)
//     * 429, attempt < MaxRetries (3)          → wait error.details[].retryDelay ("5s") else 5/15/30 s, retry
//     * 429 after 3 retries                    → LlmProviderException(StatusCode 429) → IsRateLimited
//     * other non-success                      → LlmProviderException(StatusCode), not transient
//     * HttpRequestException without status    → LlmProviderException, transient
//     * HttpClient timeout (caller not cancelled) → LlmProviderException, transient
//     * caller cancellation                    → OperationCanceledException propagates unchanged
//     * error bodies are logged with the secret replaced by "***"
//   ParseRecommendation(rawJson): {narrative, tracks}; blank title/artist dropped; malformed → ("", [])
//   ParseRetryDelay(errorBody): first positive "<seconds>s" retryDelay, else null.
// ─────────────────────────────────────────────────────────────────────────────

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class LlmGatewayBaseTests
{
    private readonly FakeHttpMessageHandler _handler = new();
    private readonly CapturingLogger<LlmGatewayBaseTests> _logger = new();
    private readonly RecordingDelay _delay = new();

    private TestGateway CreateSut(TimeSpan? timeout = null)
    {
        var client = new HttpClient(_handler);
        if (timeout is { } t) client.Timeout = t;
        return new TestGateway(client, _logger) { Delay = _delay.Invoke };
    }

    private static string RateLimitBody(string retryDelayJson) =>
        $$"""{ "error": { "code": 429, "details": [ { "reason": "quota" }, { "retryDelay": {{retryDelayJson}} } ] } }""";

    // ── Success ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Success_ReturnsTheParsedResponse_WithoutDelaying()
    {
        _handler.Respond(HttpStatusCode.OK, "hello");

        var result = await CreateSut().RunAsync();

        result.Should().Be("hello");
        _handler.Requests.Should().ContainSingle();
        _delay.Delays.Should().BeEmpty();
    }

    [Fact]
    public void DefaultDelay_IsTaskDelay_AndConstantsMatchTheLegacyRetryPolicy()
    {
        var sut = new TestGateway(new HttpClient(_handler), _logger);

        sut.Delay.Method.DeclaringType.Should().Be(typeof(Task));
        sut.Delay.Method.Name.Should().Be(nameof(Task.Delay));
        sut.ProviderName.Should().Be("Test");
        LlmGatewayBase.MaxRetries.Should().Be(3);
        LlmGatewayBase.FallbackRetryDelays.Should().Equal(
            TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30));
    }

    // ── 429 retries ──────────────────────────────────────────────────────────

    [Fact]
    public async Task RateLimited_WithParsedRetryDelay_WaitsThatLong_ThenSucceeds()
    {
        _handler.Respond(HttpStatusCode.TooManyRequests, RateLimitBody("\"7s\""))
            .Respond(HttpStatusCode.OK, "done");

        var result = await CreateSut().RunAsync();

        result.Should().Be("done");
        _delay.Delays.Should().Equal(TimeSpan.FromSeconds(7));
        _handler.Requests.Should().HaveCount(2);
        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.Text.Contains("Rate limit hit, retrying in 7s (attempt 1/3)"));
    }

    [Fact]
    public async Task RateLimited_WithoutDetails_UsesTheFallbackDelays_5_15_30()
    {
        _handler.Respond(HttpStatusCode.TooManyRequests)
            .Respond(HttpStatusCode.TooManyRequests, "{}")
            .Respond(HttpStatusCode.TooManyRequests, "not json")
            .Respond(HttpStatusCode.OK, "finally");

        var result = await CreateSut().RunAsync();

        result.Should().Be("finally");
        _delay.Delays.Should().Equal(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task RateLimited_AfterThreeRetries_ThrowsRateLimitedProviderException()
    {
        for (var i = 0; i < 4; i++) _handler.Respond(HttpStatusCode.TooManyRequests);

        var act = () => CreateSut().RunAsync();

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.IsRateLimited.Should().BeTrue();
        ex.StatusCode.Should().Be(429);
        ex.IsTransientConnectionFailure.Should().BeFalse();
        ex.ProviderName.Should().Be("Test");
        ex.Message.Should().Be("Test rate limit exceeded after 3 retries.");
        _handler.Requests.Should().HaveCount(4);
        _delay.Delays.Should().HaveCount(3);
    }

    [Fact]
    public async Task CallerCancellationDuringTheRetryDelay_PropagatesOperationCanceled()
    {
        using var cts = new CancellationTokenSource();
        _handler.Enqueue((_, _) =>
        {
            cts.Cancel();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
        });

        var act = () => CreateSut().RunAsync(cancellationToken: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _handler.Requests.Should().ContainSingle();
    }

    // ── Non-success ──────────────────────────────────────────────────────────

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task NonSuccess_ThrowsNonTransientProviderException_WithStatusCode_AndNoRetry(HttpStatusCode status)
    {
        _handler.Respond(status, """{ "error": "boom" }""");

        var act = () => CreateSut().RunAsync();

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.StatusCode.Should().Be((int)status);
        ex.IsTransientConnectionFailure.Should().BeFalse();
        ex.IsRateLimited.Should().BeFalse();
        ex.Message.Should().Be($"Test returned HTTP {(int)status}.");
        _handler.Requests.Should().ContainSingle();
        _delay.Delays.Should().BeEmpty();
        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.Text.Contains("""{ "error": "boom" }"""));
    }

    [Fact]
    public async Task ErrorBody_IsLoggedWithTheSecretRedacted()
    {
        _handler.Respond(HttpStatusCode.BadRequest, "invalid key super-secret-key given");

        var act = () => CreateSut().RunAsync(redactedSecret: "super-secret-key");

        await act.Should().ThrowAsync<LlmProviderException>();
        _logger.AllText.Should().NotContain("super-secret-key").And.Contain("invalid key *** given");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task ErrorBody_WithoutSecret_IsLoggedVerbatim(string? secret)
    {
        _handler.Respond(HttpStatusCode.BadGateway, "upstream says no");

        var act = () => CreateSut().RunAsync(redactedSecret: secret);

        await act.Should().ThrowAsync<LlmProviderException>();
        _logger.AllText.Should().Contain("upstream says no");
    }

    // ── Transport failures ───────────────────────────────────────────────────

    [Fact]
    public async Task HttpRequestExceptionWithoutStatus_IsTransient()
    {
        var inner = new HttpRequestException("connection refused");
        _handler.Throw(inner);

        var act = () => CreateSut().RunAsync();

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.IsTransientConnectionFailure.Should().BeTrue();
        ex.StatusCode.Should().BeNull();
        ex.InnerException.Should().BeSameAs(inner);
        ex.Message.Should().Be("Test request failed.");
    }

    [Fact]
    public async Task HttpRequestExceptionWithStatus_IsNotTransient_AndKeepsTheStatus()
    {
        _handler.Throw(new HttpRequestException("bad gateway", null, HttpStatusCode.BadGateway));

        var act = () => CreateSut().RunAsync();

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.IsTransientConnectionFailure.Should().BeFalse();
        ex.StatusCode.Should().Be(502);
    }

    [Fact]
    public async Task HttpClientTimeout_IsTransient()
    {
        _handler.Hang();

        var act = () => CreateSut(TimeSpan.FromMilliseconds(50)).RunAsync();

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.IsTransientConnectionFailure.Should().BeTrue();
        ex.StatusCode.Should().BeNull();
        ex.InnerException.Should().BeOfType<TaskCanceledException>();
        ex.Message.Should().Be("Test request timed out.");
    }

    [Fact]
    public async Task CallerCancellation_PropagatesOperationCanceledUnchanged()
    {
        using var cts = new CancellationTokenSource();
        _handler.Hang();

        var task = CreateSut().RunAsync(cancellationToken: cts.Token);
        cts.CancelAfter(20);
        var act = () => task;

        var ex = (await act.Should().ThrowAsync<OperationCanceledException>()).Which;
        ex.Should().NotBeOfType<LlmProviderException>();
        ex.CancellationToken.Should().Be(cts.Token);
    }

    // ── ParseRecommendation ──────────────────────────────────────────────────

    [Fact]
    public void ParseRecommendation_ReadsNarrativeAndTracks_DroppingBlankTitlesOrArtists()
    {
        const string json =
            """
            {
              "narrative": "Late-night jazz.",
              "tracks": [
                { "title": "So What", "artist": "Miles Davis", "album": "Kind of Blue" },
                { "title": "Naima", "artist": "John Coltrane" },
                { "title": "Blue", "artist": "Joni Mitchell", "album": null },
                { "title": "", "artist": "Nobody" },
                { "title": "No Artist", "artist": "   " },
                { "title": null, "artist": "Null Title" },
                { "artist": "Missing Title" },
                { "title": "Missing Artist" }
              ]
            }
            """;

        var result = CreateSut().Parse(json);

        result.Narrative.Should().Be("Late-night jazz.");
        result.Tracks.Select(t => (t.Title, t.Artist, t.Album)).Should().Equal(
            ("So What", "Miles Davis", "Kind of Blue"),
            ("Naima", "John Coltrane", null),
            ("Blue", "Joni Mitchell", null));
        _logger.AllText.Should().Contain("Parsed 3 tracks");
    }

    [Theory]
    [InlineData("""{ "tracks": [] }""")]
    [InlineData("""{ "narrative": null, "tracks": [] }""")]
    public void ParseRecommendation_MissingOrNullNarrative_IsEmpty(string json)
    {
        CreateSut().Parse(json).Narrative.Should().BeEmpty();
    }

    [Theory]
    [InlineData("""{ "narrative": "Only words" }""")]
    [InlineData("""{ "narrative": "Only words", "tracks": "not an array" }""")]
    public void ParseRecommendation_MissingOrNonArrayTracks_KeepsNarrative_WithNoTracks(string json)
    {
        var result = CreateSut().Parse(json);

        result.Narrative.Should().Be("Only words");
        result.Tracks.Should().BeEmpty();
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("")]
    [InlineData("""{ "narrative": "cut off""")]
    [InlineData("[1, 2, 3]")]
    [InlineData("""{ "narrative": 42 }""")]
    [InlineData("""{ "narrative": "x", "tracks": [ "just a string" ] }""")]
    public void ParseRecommendation_MalformedJson_DegradesToAnEmptyResult(string json)
    {
        var result = CreateSut().Parse(json);

        result.Should().BeEquivalentTo(new LlmRecommendationResult(string.Empty, []));
        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Error && e.Text.Contains("Failed to parse"));
    }

    // ── ParseRetryDelay ──────────────────────────────────────────────────────

    [Theory]
    [InlineData("\"5s\"", 5)]
    [InlineData("\"12.5s\"", 12.5)]
    public void ParseRetryDelay_ReadsSeconds(string retryDelayJson, double expectedSeconds)
    {
        LlmGatewayBase.ParseRetryDelay(RateLimitBody(retryDelayJson))
            .Should().Be(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Theory]
    [InlineData("\"0s\"")]
    [InlineData("\"-3s\"")]
    [InlineData("\"5m\"")]
    [InlineData("\"fives\"")]
    [InlineData("null")]
    [InlineData("5")]
    public void ParseRetryDelay_IgnoresUnusableValues(string retryDelayJson)
    {
        LlmGatewayBase.ParseRetryDelay(RateLimitBody(retryDelayJson)).Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{ "message": "no error object" }""")]
    [InlineData("""{ "error": { "code": 429 } }""")]
    [InlineData("""{ "error": { "details": "not an array" } }""")]
    [InlineData("""{ "error": { "details": [ { "reason": "quota" } ] } }""")]
    public void ParseRetryDelay_WithoutAUsableDetail_ReturnsNull(string body)
    {
        LlmGatewayBase.ParseRetryDelay(body).Should().BeNull();
    }

    [Fact]
    public async Task ReadJsonAsync_ReadsTheResponseBody()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{ "a": 1 }""") };

        var json = await TestGateway.ReadJson(response);

        json.GetProperty("a").GetInt32().Should().Be(1);
    }

    private sealed class TestGateway(HttpClient client, ILogger logger) : LlmGatewayBase("Test", logger)
    {
        public Task<string> RunAsync(string? redactedSecret = null, CancellationToken cancellationToken = default) =>
            ExecuteWithRetryAsync(
                ct => client.GetAsync("http://llm.test/run", ct),
                (response, ct) => response.Content.ReadAsStringAsync(ct),
                "Test/Run",
                redactedSecret,
                cancellationToken);

        public LlmRecommendationResult Parse(string rawJson) => ParseRecommendation(rawJson);

        public static Task<JsonElement> ReadJson(HttpResponseMessage response) =>
            ReadJsonAsync(response, CancellationToken.None);
    }
}
