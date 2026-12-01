// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #52, Epic #3 FR-4.2 / AC-9) - GeminiGateway : IGeminiGateway.
//
//   * settings via IAppSettingsReader: GEMINI_API_KEY (fallback ""), GEMINI_MODEL (overridable by the
//     `model` argument), GEMINI_BASE_URL; DIARY_SYSTEM_INSTRUCTION for diary entries
//   * POST {base}/v1beta/models/{model}:generateContent?key={key}
//   * recommendation payload: systemInstruction (omitted when null), contents = history + user prompt,
//     generationConfig.responseMimeType = application/json + responseSchema {narrative, tracks[]}
//   * only the sanitized URL (key=***) is logged; the raw key never appears in any log line
//   * diary: text returned; null text → InvalidOperationException("Gemini returned empty diary text.")
//   * a missing API key is still sent (legacy behaviour) and logged as a warning; the provider's
//     rejection surfaces as LlmProviderException with its status code
// ─────────────────────────────────────────────────────────────────────────────

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class GeminiGatewayTests
{
    private const string ApiKey = "AIzaTopSecretGeminiKey-0123456789";
    private const string BaseUrl = "https://gemini.example.test";
    private const string Model = "gemini-test";

    private readonly FakeHttpMessageHandler _handler = new();
    private readonly CapturingLogger<GeminiGateway> _logger = new();
    private readonly RecordingDelay _delay = new();
    private readonly FakeSettingsReader _settings = new FakeSettingsReader()
        .Set(AppSettingKeys.GeminiApiKey, ApiKey)
        .Set(AppSettingKeys.GeminiModel, Model)
        .Set(AppSettingKeys.GeminiBaseUrl, BaseUrl);

    private GeminiGateway CreateSut() =>
        new(new HttpClient(_handler), _settings, _logger) { Delay = _delay.Invoke };

    private static string Candidate(string? text) =>
        JsonSerializer.Serialize(new { candidates = new[] { new { content = new { role = "model", parts = new[] { new { text } } } } } });

    private const string RecoJson =
        """{ "narrative": "Rainy jazz.", "tracks": [ { "title": "So What", "artist": "Miles Davis", "album": "Kind of Blue" }, { "title": " ", "artist": "Blank" } ] }""";

    private static IReadOnlyList<ConversationMessage> History() =>
    [
        ConversationMessage.Create(ConversationMessage.UserRole, "earlier question"),
        ConversationMessage.Create(ConversationMessage.ModelRole, "earlier answer"),
    ];

    // ── Recommendations ──────────────────────────────────────────────────────

    [Fact]
    public async Task GetRecommendation_PostsToTheConfiguredModelUrl_WithTheKeyInTheQuery()
    {
        _handler.Respond(HttpStatusCode.OK, Candidate(RecoJson));

        await CreateSut().GetRecommendationAsync("now", []);

        var request = _handler.Requests.Should().ContainSingle().Which;
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.ToString().Should().Be($"{BaseUrl}/v1beta/models/{Model}:generateContent?key={ApiKey}");
    }

    [Fact]
    public async Task GetRecommendation_SendsSystemInstruction_HistoryThenPrompt_AndTheJsonSchema()
    {
        _handler.Respond(HttpStatusCode.OK, Candidate(RecoJson));

        await CreateSut().GetRecommendationAsync("now please", History(), "be a curator");

        var body = _handler.Requests.Single().Json;
        body.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString().Should().Be("be a curator");

        var contents = body.GetProperty("contents").EnumerateArray()
            .Select(c => (c.GetProperty("role").GetString(), c.GetProperty("parts")[0].GetProperty("text").GetString()))
            .ToList();
        contents.Should().Equal(("user", "earlier question"), ("model", "earlier answer"), ("user", "now please"));

        var config = body.GetProperty("generationConfig");
        config.GetProperty("responseMimeType").GetString().Should().Be("application/json");
        var schema = config.GetProperty("responseSchema");
        schema.GetProperty("type").GetString().Should().Be("OBJECT");
        schema.GetProperty("properties").GetProperty("narrative").GetProperty("type").GetString().Should().Be("STRING");
        schema.GetProperty("required").EnumerateArray().Select(e => e.GetString()).Should().Equal("narrative", "tracks");
        var tracks = schema.GetProperty("properties").GetProperty("tracks");
        tracks.GetProperty("type").GetString().Should().Be("ARRAY");
        var items = tracks.GetProperty("items");
        items.GetProperty("type").GetString().Should().Be("OBJECT");
        items.GetProperty("properties").EnumerateObject().Select(p => (p.Name, p.Value.GetProperty("type").GetString()))
            .Should().Equal(("title", "STRING"), ("artist", "STRING"), ("album", "STRING"));
        items.GetProperty("required").EnumerateArray().Select(e => e.GetString()).Should().Equal("title", "artist");
    }

    [Fact]
    public async Task GetRecommendation_WithoutSystemInstruction_OmitsIt()
    {
        _handler.Respond(HttpStatusCode.OK, Candidate(RecoJson));

        await CreateSut().GetRecommendationAsync("now", []);

        var body = _handler.Requests.Single().Json;
        body.TryGetProperty("systemInstruction", out _).Should().BeFalse();
        body.GetProperty("contents").GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task GetRecommendation_ModelArgument_OverridesTheConfiguredModel()
    {
        _handler.Respond(HttpStatusCode.OK, Candidate(RecoJson));

        await CreateSut().GetRecommendationAsync("now", [], model: "gemini-2.5-flash");

        _handler.Requests.Single().Uri.AbsolutePath.Should().Be("/v1beta/models/gemini-2.5-flash:generateContent");
        _settings.StringReads.Should().NotContain(r => r.Key == AppSettingKeys.GeminiModel);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task GetRecommendation_NoModelArgument_UsesTheSettingWithItsDomainDefault(string? model)
    {
        var settings = new FakeSettingsReader().Set(AppSettingKeys.GeminiApiKey, ApiKey);
        _handler.Respond(HttpStatusCode.OK, Candidate(RecoJson));
        var sut = new GeminiGateway(new HttpClient(_handler), settings, _logger);

        await sut.GetRecommendationAsync("now", [], model: model);

        _handler.Requests.Single().Uri.ToString().Should().Be(
            $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-pro:generateContent?key={ApiKey}");
        settings.StringReads.Should().Contain((AppSettingKeys.GeminiModel, SettingDefaults.All[AppSettingKeys.GeminiModel]));
        settings.StringReads.Should().Contain((AppSettingKeys.GeminiBaseUrl, SettingDefaults.All[AppSettingKeys.GeminiBaseUrl]));
        settings.StringReads.Should().Contain((AppSettingKeys.GeminiApiKey, string.Empty));
    }

    [Fact]
    public async Task GetRecommendation_TrailingSlashBaseUrl_AndModelAreNormalizedAndEscaped()
    {
        _settings.Set(AppSettingKeys.GeminiBaseUrl, BaseUrl + "/").Set(AppSettingKeys.GeminiApiKey, "k+y&x=1");
        _handler.Respond(HttpStatusCode.OK, Candidate(RecoJson));

        await CreateSut().GetRecommendationAsync("now", [], model: "a/b");

        _handler.Requests.Single().Uri.OriginalString.Should().Be(
            $"{BaseUrl}/v1beta/models/a%2Fb:generateContent?key=k%2By%26x%3D1");
    }

    [Fact]
    public async Task GetRecommendation_ParsesTheCandidateText_DroppingBlankTracks()
    {
        _handler.Respond(HttpStatusCode.OK, Candidate(RecoJson));

        var result = await CreateSut().GetRecommendationAsync("now", []);

        result.Narrative.Should().Be("Rainy jazz.");
        result.Tracks.Should().ContainSingle().Which.Title.Should().Be("So What");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("this is not json")]
    public async Task GetRecommendation_NullOrMalformedCandidateText_DegradesToEmpty(string? text)
    {
        _handler.Respond(HttpStatusCode.OK, Candidate(text));

        var result = await CreateSut().GetRecommendationAsync("now", []);

        result.Narrative.Should().BeEmpty();
        result.Tracks.Should().BeEmpty();
    }

    [Fact]
    public async Task GetRecommendation_LogsOnlyTheSanitizedUrl_NeverTheRawKey()
    {
        _handler.Respond(HttpStatusCode.TooManyRequests, $$"""{ "error": { "message": "quota for {{ApiKey}}", "details": [ { "retryDelay": "2s" } ] } }""")
            .Respond(HttpStatusCode.OK, Candidate(RecoJson));

        await CreateSut().GetRecommendationAsync("now", History());

        _logger.AllText.Should().Contain($"{BaseUrl}/v1beta/models/{Model}:generateContent?key=***");
        _logger.AllText.Should().NotContain(ApiKey);
        _delay.Delays.Should().Equal(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task GetRecommendation_RetriesExhausted_ThrowsRateLimitedGeminiException()
    {
        for (var i = 0; i < 4; i++) _handler.Respond(HttpStatusCode.TooManyRequests);

        var act = () => CreateSut().GetRecommendationAsync("now", []);

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.IsRateLimited.Should().BeTrue();
        ex.ProviderName.Should().Be("Gemini");
        _delay.Delays.Should().Equal(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task GetRecommendation_ServerError_IsNonTransient()
    {
        _handler.Respond(HttpStatusCode.InternalServerError);

        var act = () => CreateSut().GetRecommendationAsync("now", []);

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.StatusCode.Should().Be(500);
        ex.IsTransientConnectionFailure.Should().BeFalse();
    }

    [Fact]
    public async Task GetRecommendation_ConnectionFailure_IsTransient_AndNeverMentionsTheKey()
    {
        _handler.Throw(new HttpRequestException("No such host is known. (gemini.example.test:443)"));

        var act = () => CreateSut().GetRecommendationAsync("now", []);

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.IsTransientConnectionFailure.Should().BeTrue();
        ex.ToString().Should().NotContain(ApiKey);
    }

    [Fact]
    public async Task GetRecommendation_CallerCancellation_PropagatesOperationCanceled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _handler.Hang();

        var act = () => CreateSut().GetRecommendationAsync("now", [], cancellationToken: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task MissingApiKey_IsWarned_StillSent_AndTheRejectionIsAProviderException()
    {
        var settings = new FakeSettingsReader().Set(AppSettingKeys.GeminiBaseUrl, BaseUrl);
        _handler.Respond(HttpStatusCode.BadRequest, """{ "error": { "message": "API key not valid." } }""");
        var sut = new GeminiGateway(new HttpClient(_handler), settings, _logger);

        var act = () => sut.GetRecommendationAsync("now", []);

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.StatusCode.Should().Be(400);
        _handler.Requests.Single().Uri.Query.Should().Be("?key=");
        _logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning && e.Text.Contains("GEMINI_API_KEY is not configured"));
    }

    // ── Diary ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GenerateDiaryEntry_SendsTheDiarySystemInstruction_AndThePrompt_ReturningTheText()
    {
        _settings.Set(AppSettingKeys.DiarySystemInstruction, "write a diary");
        _handler.Respond(HttpStatusCode.OK, Candidate("Dear diary, today..."));

        var text = await CreateSut().GenerateDiaryEntryAsync("Date: 2026-11-30");

        text.Should().Be("Dear diary, today...");
        var request = _handler.Requests.Single();
        request.Uri.ToString().Should().Be($"{BaseUrl}/v1beta/models/{Model}:generateContent?key={ApiKey}");
        var body = request.Json;
        body.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString().Should().Be("write a diary");
        body.GetProperty("contents").GetArrayLength().Should().Be(1);
        body.GetProperty("contents")[0].GetProperty("role").GetString().Should().Be("user");
        body.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString().Should().Be("Date: 2026-11-30");
        body.TryGetProperty("generationConfig", out _).Should().BeFalse();
        _logger.AllText.Should().NotContain(ApiKey).And.Contain("key=***");
    }

    [Fact]
    public async Task GenerateDiaryEntry_UsesTheDomainDefaultInstruction_AndHonoursTheModelArgument()
    {
        _handler.Respond(HttpStatusCode.OK, Candidate("entry"));

        await CreateSut().GenerateDiaryEntryAsync("prompt", "gemini-2.5-flash");

        _settings.StringReads.Should().Contain((AppSettingKeys.DiarySystemInstruction, PromptDefaults.DiarySystemInstruction));
        var request = _handler.Requests.Single();
        request.Uri.AbsolutePath.Should().Be("/v1beta/models/gemini-2.5-flash:generateContent");
        request.Json.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString()
            .Should().Be(PromptDefaults.DiarySystemInstruction);
    }

    [Fact]
    public async Task GenerateDiaryEntry_NullText_ThrowsInvalidOperation()
    {
        _handler.Respond(HttpStatusCode.OK, Candidate(null));

        var act = () => CreateSut().GenerateDiaryEntryAsync("prompt");

        await act.Should().ThrowExactlyAsync<InvalidOperationException>().WithMessage("Gemini returned empty diary text.");
    }

    [Fact]
    public async Task GenerateDiaryEntry_NonSuccess_ThrowsProviderException_NotInvalidOperation()
    {
        _handler.Respond(HttpStatusCode.ServiceUnavailable);

        var act = () => CreateSut().GenerateDiaryEntryAsync("prompt");

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.Should().NotBeAssignableTo<InvalidOperationException>("DiaryController maps InvalidOperationException to 422");
        ex.StatusCode.Should().Be(503);
    }
}
