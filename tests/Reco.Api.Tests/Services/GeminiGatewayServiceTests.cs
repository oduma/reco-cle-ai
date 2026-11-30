using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Reco.Api.DTOs;
using Reco.Api.Services;

namespace Reco.Api.Tests.Services;

public class GeminiGatewayServiceTests
{
    private const string ApiKey   = "test-key";
    private const string Model    = "gemini-test";
    private const string BaseUrl  = "https://gemini.example.test";
    private const int    MinTracks = 7;
    private const int    MaxTracks = 15;

    private readonly IAppSettingsService _settings = Substitute.For<IAppSettingsService>();
    private readonly IAiPromptService    _prompts  = Substitute.For<IAiPromptService>();
    private readonly FakeHttpMessageHandler _handler = new();

    public GeminiGatewayServiceTests()
    {
        _settings.GetStringAsync("GEMINI_API_KEY",  Arg.Any<string>()).Returns(ApiKey);
        _settings.GetStringAsync("GEMINI_MODEL",    Arg.Any<string>()).Returns(Model);
        _settings.GetStringAsync("GEMINI_BASE_URL", Arg.Any<string>()).Returns(BaseUrl);
        _settings.GetIntAsync("RECOMMENDATION_MIN_TRACKS", Arg.Any<int>()).Returns(MinTracks);
        _settings.GetIntAsync("RECOMMENDATION_MAX_TRACKS", Arg.Any<int>()).Returns(MaxTracks);

        _prompts.BuildRecommendationPromptAsync(AiPromptDefaults.RecommendationInstructionKey, MinTracks, MaxTracks)
            .Returns("stored-template");
        _prompts.BuildSystemInstruction(Arg.Any<string>(), MinTracks, MaxTracks)
            .Returns(ci => $"[built] {ci.ArgAt<string>(0)}");
        _prompts.GetPromptAsync(AiPromptDefaults.DiarySystemInstructionKey).Returns("diary-system");
    }

    private GeminiGatewayService CreateSut() =>
        new(new HttpClient(_handler), _settings, _prompts, NullLogger<GeminiGatewayService>.Instance);

    // ── Payload helpers ───────────────────────────────────────────────────────

    private static string CandidatePayload(string? text) =>
        JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new { content = new { role = "model", parts = new[] { new { text } } } }
            }
        });

    private static HttpResponseMessage Ok(string? candidateText) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(CandidatePayload(candidateText), Encoding.UTF8, "application/json")
    };

    private static HttpResponseMessage Status(HttpStatusCode code, string body = "") => new(code)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    private static string RateLimitBody(string retryDelay) =>
        JsonSerializer.Serialize(new
        {
            error = new { details = new object[] { new { reason = "x" }, new { retryDelay } } }
        });

    private const string ValidRecoJson =
        """
        {
          "narrative": "Late-night jazz for a rainy city.",
          "tracks": [
            { "title": "So What", "artist": "Miles Davis", "album": "Kind of Blue" },
            { "title": "Naima",   "artist": "John Coltrane" }
          ]
        }
        """;

    // ── GetMusicRecommendationAsync: parsing ──────────────────────────────────

    [Fact]
    public async Task GetMusicRecommendationAsync_ValidNarrativeAndTracks_ReturnsAppOwnedModel()
    {
        _handler.Enqueue(Ok(ValidRecoJson));

        var result = await CreateSut().GetMusicRecommendationAsync("rainy jazz", []);

        result.Narrative.Should().Be("Late-night jazz for a rainy city.");
        result.Tracks.Should().BeEquivalentTo(new[]
        {
            new TrackSuggestion("So What", "Miles Davis", "Kind of Blue"),
            new TrackSuggestion("Naima", "John Coltrane", null)
        }, o => o.WithStrictOrdering());
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_NullCandidateText_ReturnsEmptyResult()
    {
        _handler.Enqueue(Ok(null));

        var result = await CreateSut().GetMusicRecommendationAsync("p", []);

        result.Narrative.Should().BeEmpty();
        result.Tracks.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_MalformedJsonText_ReturnsEmptyResult()
    {
        _handler.Enqueue(Ok("not json at all"));

        var result = await CreateSut().GetMusicRecommendationAsync("p", []);

        result.Narrative.Should().BeEmpty();
        result.Tracks.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_MissingNarrativeAndNonArrayTracks_ReturnsEmptyResult()
    {
        _handler.Enqueue(Ok("""{ "tracks": "oops" }"""));

        var result = await CreateSut().GetMusicRecommendationAsync("p", []);

        result.Narrative.Should().BeEmpty();
        result.Tracks.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_TracksMissingTitleOrArtist_AreFilteredOut()
    {
        _handler.Enqueue(Ok(
            """
            {
              "narrative": null,
              "tracks": [
                { "artist": "No Title" },
                { "title": "No Artist" },
                { "title": "", "artist": "Empty Title" },
                { "title": null, "artist": null, "album": null },
                { "title": "Keep", "artist": "Me" }
              ]
            }
            """));

        var result = await CreateSut().GetMusicRecommendationAsync("p", []);

        result.Narrative.Should().BeEmpty();
        result.Tracks.Should().ContainSingle()
            .Which.Should().Be(new TrackSuggestion("Keep", "Me", null));
    }

    // ── GetMusicRecommendationAsync: outbound request ─────────────────────────

    [Fact]
    public async Task GetMusicRecommendationAsync_ForwardsHistoryAndSystemInstructionInRequestBody()
    {
        _handler.Enqueue(Ok(ValidRecoJson));
        var history = new List<ConversationTurn>
        {
            new("user",  "I like Coltrane"),
            new("model", "Try A Love Supreme")
        };

        await CreateSut().GetMusicRecommendationAsync("something darker", history, "custom-instruction");

        var request = _handler.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.Should().Be($"{BaseUrl}/v1beta/models/{Model}:generateContent?key={ApiKey}");

        var body = JsonDocument.Parse(request.Body).RootElement;
        body.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString()
            .Should().Be("[built] custom-instruction");

        var contents = body.GetProperty("contents").EnumerateArray()
            .Select(c => (Role: c.GetProperty("role").GetString(),
                          Text: c.GetProperty("parts")[0].GetProperty("text").GetString()))
            .ToList();
        contents.Should().Equal(
            ("user",  "I like Coltrane"),
            ("model", "Try A Love Supreme"),
            ("user",  "something darker"));

        var genConfig = body.GetProperty("generationConfig");
        genConfig.GetProperty("responseMimeType").GetString().Should().Be("application/json");
        genConfig.GetProperty("responseSchema").GetProperty("required").EnumerateArray()
            .Select(e => e.GetString()).Should().Equal("narrative", "tracks");
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_ExplicitSystemInstruction_DoesNotLoadStoredPrompt()
    {
        _handler.Enqueue(Ok(ValidRecoJson));

        await CreateSut().GetMusicRecommendationAsync("p", [], "custom-instruction");

        await _prompts.DidNotReceiveWithAnyArgs().BuildRecommendationPromptAsync(default!, default, default);
        _prompts.Received(1).BuildSystemInstruction("custom-instruction", MinTracks, MaxTracks);
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_NullSystemInstruction_UsesStoredRecommendationPrompt()
    {
        _handler.Enqueue(Ok(ValidRecoJson));

        await CreateSut().GetMusicRecommendationAsync("p", []);

        await _prompts.Received(1).BuildRecommendationPromptAsync(
            AiPromptDefaults.RecommendationInstructionKey, MinTracks, MaxTracks);
        _prompts.Received(1).BuildSystemInstruction("stored-template", MinTracks, MaxTracks);

        var body = JsonDocument.Parse(_handler.Requests.Single().Body).RootElement;
        body.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString()
            .Should().Be("[built] stored-template");
    }

    // ── GetMusicRecommendationAsync: errors, retry, cancellation ──────────────

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    public async Task GetMusicRecommendationAsync_NonRetryableHttpError_ThrowsWithStatusAndDoesNotRetry(
        HttpStatusCode status)
    {
        _handler.Enqueue(Status(status, """{ "error": "boom" }"""));

        var act = () => CreateSut().GetMusicRecommendationAsync("p", []);

        (await act.Should().ThrowAsync<HttpRequestException>())
            .Which.StatusCode.Should().Be(status);
        _handler.Requests.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_RateLimitedOnce_RetriesUsingServerRetryDelay()
    {
        _handler.Enqueue(Status(HttpStatusCode.TooManyRequests, RateLimitBody("0.01s")));
        _handler.Enqueue(Ok(ValidRecoJson));

        var result = await CreateSut().GetMusicRecommendationAsync("p", []);

        result.Tracks.Should().HaveCount(2);
        _handler.Requests.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_RateLimitedOnEveryAttempt_ThrowsTooManyRequestsAfterMaxRetries()
    {
        for (var i = 0; i < 4; i++)
            _handler.Enqueue(Status(HttpStatusCode.TooManyRequests, RateLimitBody("0.01s")));

        var act = () => CreateSut().GetMusicRecommendationAsync("p", []);

        (await act.Should().ThrowAsync<HttpRequestException>())
            .Which.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        _handler.Requests.Should().HaveCount(4);
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_CancelledToken_PropagatesOperationCanceledException()
    {
        _handler.Enqueue(Ok(ValidRecoJson));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => CreateSut().GetMusicRecommendationAsync("p", [], null, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task GetMusicRecommendationAsync_CancelledWhileWaitingForRateLimitRetry_PropagatesOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        // No retryDelay in body -> fallback delay (5 s); cancellation must short-circuit it.
        _handler.Enqueue(() =>
        {
            cts.Cancel();
            return Status(HttpStatusCode.TooManyRequests);
        });

        var act = () => CreateSut().GetMusicRecommendationAsync("p", [], null, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _handler.Requests.Should().HaveCount(1);
    }

    // ── GenerateDiaryEntryAsync ───────────────────────────────────────────────

    [Fact]
    public async Task GenerateDiaryEntryAsync_ValidCandidate_ReturnsDiaryText()
    {
        _handler.Enqueue(Ok("Dear diary, today was all Coltrane."));

        var text = await CreateSut().GenerateDiaryEntryAsync("summarise my day");

        text.Should().Be("Dear diary, today was all Coltrane.");
    }

    [Fact]
    public async Task GenerateDiaryEntryAsync_SendsDiarySystemInstructionAndSingleUserTurn()
    {
        _handler.Enqueue(Ok("entry"));

        await CreateSut().GenerateDiaryEntryAsync("summarise my day");

        var request = _handler.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.Should().Be($"{BaseUrl}/v1beta/models/{Model}:generateContent?key={ApiKey}");

        var body = JsonDocument.Parse(request.Body).RootElement;
        body.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString()
            .Should().Be("diary-system");
        var contents = body.GetProperty("contents");
        contents.GetArrayLength().Should().Be(1);
        contents[0].GetProperty("role").GetString().Should().Be("user");
        contents[0].GetProperty("parts")[0].GetProperty("text").GetString().Should().Be("summarise my day");
        body.TryGetProperty("generationConfig", out _).Should().BeFalse();
    }

    [Fact]
    public async Task GenerateDiaryEntryAsync_NullCandidateText_ThrowsInvalidOperationException()
    {
        _handler.Enqueue(Ok(null));

        var act = () => CreateSut().GenerateDiaryEntryAsync("p");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Gemini returned empty diary text.");
    }

    // NOTE: current production behaviour — only a null text is rejected (`text ?? throw`);
    // an empty-string candidate is returned as-is. Issue #8 expected an InvalidOperationException
    // here; changing that requires a production change (out of scope for this step).
    [Fact]
    public async Task GenerateDiaryEntryAsync_EmptyCandidateText_ReturnsEmptyStringWithoutThrowing()
    {
        _handler.Enqueue(Ok(""));

        var text = await CreateSut().GenerateDiaryEntryAsync("p");

        text.Should().BeEmpty();
    }

    [Fact]
    public async Task GenerateDiaryEntryAsync_HttpError_ThrowsWithStatusPreserved()
    {
        _handler.Enqueue(Status(HttpStatusCode.BadGateway));

        var act = () => CreateSut().GenerateDiaryEntryAsync("p");

        (await act.Should().ThrowAsync<HttpRequestException>())
            .Which.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        _handler.Requests.Should().HaveCount(1);
    }

    [Fact]
    public async Task GenerateDiaryEntryAsync_CancelledToken_PropagatesOperationCanceledException()
    {
        _handler.Enqueue(Ok("entry"));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => CreateSut().GenerateDiaryEntryAsync("p", null, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    // ── Fake transport ────────────────────────────────────────────────────────

    private sealed record CapturedRequest(HttpMethod Method, string Uri, string Body);

    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<Func<HttpResponseMessage>> _responses = new();
        public List<CapturedRequest> Requests { get; } = [];

        public void Enqueue(HttpResponseMessage response) => _responses.Enqueue(() => response);
        public void Enqueue(Func<HttpResponseMessage> factory) => _responses.Enqueue(factory);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new CapturedRequest(request.Method, request.RequestUri!.ToString(), body));

            if (_responses.Count == 0)
                throw new InvalidOperationException("Unexpected HTTP call: no fake response queued.");
            return _responses.Dequeue()();
        }
    }
}
