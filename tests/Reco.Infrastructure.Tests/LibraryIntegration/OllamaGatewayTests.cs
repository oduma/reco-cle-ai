// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #52, Epic #3 FR-4.2 / AC-9) - OllamaGateway : IOllamaGateway.
//
//   * settings via IAppSettingsReader: OLLAMA_BASE_URL, OLLAMA_WHISPER_MODEL (default when the `model`
//     argument is null/blank); DIARY_SYSTEM_INSTRUCTION for diary entries
//   * POST {base}/v1/chat/completions (OpenAI-compatible endpoint, as in the legacy service)
//   * recommendation payload: { model, messages, stream = false, response_format = { type = json_object } }
//     messages = system (omitted when null) + history ("model" → "assistant") + user prompt
//   * diary payload: { model, messages = [system, user], stream = false } (no response_format);
//     null content → "" (legacy behaviour)
// ─────────────────────────────────────────────────────────────────────────────

using System.Net;
using System.Text.Json;
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class OllamaGatewayTests
{
    private const string BaseUrl = "http://ollama.test:11434";
    private const string Whisper = "whisper-test:8b";

    private readonly FakeHttpMessageHandler _handler = new();
    private readonly CapturingLogger<OllamaGateway> _logger = new();
    private readonly RecordingDelay _delay = new();
    private readonly FakeSettingsReader _settings = new FakeSettingsReader()
        .Set(AppSettingKeys.OllamaBaseUrl, BaseUrl)
        .Set(AppSettingKeys.OllamaWhisperModel, Whisper);

    private OllamaGateway CreateSut() =>
        new(new HttpClient(_handler), _settings, _logger) { Delay = _delay.Invoke };

    private static string Completion(string? content) =>
        JsonSerializer.Serialize(new { choices = new[] { new { message = new { role = "assistant", content } } } });

    private const string RecoJson =
        """{ "narrative": "Whispered folk.", "tracks": [ { "title": "Pink Moon", "artist": "Nick Drake" }, { "title": "X", "artist": "" } ] }""";

    private static (string? Role, string? Content)[] Messages(JsonElement body) =>
        body.GetProperty("messages").EnumerateArray()
            .Select(m => (m.GetProperty("role").GetString(), m.GetProperty("content").GetString()))
            .ToArray();

    // ── Recommendations ──────────────────────────────────────────────────────

    [Fact]
    public async Task GetRecommendation_PostsTheLegacyPayload_WithRoleTranslation()
    {
        _handler.Respond(HttpStatusCode.OK, Completion(RecoJson));
        IReadOnlyList<ConversationMessage> history =
        [
            ConversationMessage.Create(ConversationMessage.UserRole, "q1"),
            ConversationMessage.Create(ConversationMessage.ModelRole, "a1"),
        ];

        var result = await CreateSut().GetRecommendationAsync("q2", history, "system text");

        var request = _handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.ToString().Should().Be($"{BaseUrl}/v1/chat/completions");
        var body = request.Json;
        body.EnumerateObject().Select(p => p.Name).Should().Equal("model", "messages", "stream", "response_format");
        body.GetProperty("model").GetString().Should().Be(Whisper);
        body.GetProperty("stream").GetBoolean().Should().BeFalse();
        body.GetProperty("response_format").GetProperty("type").GetString().Should().Be("json_object");
        Messages(body).Should().Equal(("system", "system text"), ("user", "q1"), ("assistant", "a1"), ("user", "q2"));

        result.Narrative.Should().Be("Whispered folk.");
        result.Tracks.Should().ContainSingle().Which.Artist.Should().Be("Nick Drake");
        _logger.AllText.Should().Contain($"{BaseUrl}/v1/chat/completions").And.Contain(Whisper);
    }

    [Fact]
    public async Task GetRecommendation_WithoutSystemInstruction_OmitsTheSystemMessage()
    {
        _handler.Respond(HttpStatusCode.OK, Completion(RecoJson));

        await CreateSut().GetRecommendationAsync("only", []);

        Messages(_handler.Requests.Single().Json).Should().Equal(("user", "only"));
    }

    [Fact]
    public async Task GetRecommendation_ModelArgument_OverridesWhisper()
    {
        _handler.Respond(HttpStatusCode.OK, Completion(RecoJson));

        await CreateSut().GetRecommendationAsync("q", [], model: "gemma4:e4b");

        _handler.Requests.Single().Json.GetProperty("model").GetString().Should().Be("gemma4:e4b");
        _settings.StringReads.Should().NotContain(r => r.Key == AppSettingKeys.OllamaWhisperModel);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task GetRecommendation_NoModel_UsesTheDomainDefaults(string? model)
    {
        var settings = new FakeSettingsReader();
        _handler.Respond(HttpStatusCode.OK, Completion(RecoJson));
        var sut = new OllamaGateway(new HttpClient(_handler), settings, _logger);

        await sut.GetRecommendationAsync("q", [], model: model);

        var request = _handler.Requests.Single();
        request.Uri.ToString().Should().Be("http://localhost:11434/v1/chat/completions");
        request.Json.GetProperty("model").GetString().Should().Be("llama3.1:8b");
        settings.StringReads.Should().Contain((AppSettingKeys.OllamaWhisperModel, SettingDefaults.All[AppSettingKeys.OllamaWhisperModel]));
    }

    [Fact]
    public async Task GetRecommendation_TrailingSlashBaseUrl_IsNormalized()
    {
        _settings.Set(AppSettingKeys.OllamaBaseUrl, BaseUrl + "/");
        _handler.Respond(HttpStatusCode.OK, Completion(RecoJson));

        await CreateSut().GetRecommendationAsync("q", []);

        _handler.Requests.Single().Uri.ToString().Should().Be($"{BaseUrl}/v1/chat/completions");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("sorry, here is prose instead of JSON")]
    public async Task GetRecommendation_NullOrMalformedContent_DegradesToEmpty(string? content)
    {
        _handler.Respond(HttpStatusCode.OK, Completion(content));

        var result = await CreateSut().GetRecommendationAsync("q", []);

        result.Should().BeEquivalentTo(new LlmRecommendationResult(string.Empty, []));
    }

    [Fact]
    public async Task GetRecommendation_RateLimitedThenOk_Retries()
    {
        _handler.Respond(HttpStatusCode.TooManyRequests).Respond(HttpStatusCode.OK, Completion(RecoJson));

        var result = await CreateSut().GetRecommendationAsync("q", []);

        result.Tracks.Should().ContainSingle();
        _delay.Delays.Should().Equal(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task GetRecommendation_ServerUnreachable_IsTransientOllamaFailure()
    {
        _handler.Throw(new HttpRequestException("Connection refused (localhost:11434)"));

        var act = () => CreateSut().GetRecommendationAsync("q", []);

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.ProviderName.Should().Be("Ollama");
        ex.IsTransientConnectionFailure.Should().BeTrue();
    }

    [Fact]
    public async Task GetRecommendation_ServerError_IsNonTransient()
    {
        _handler.Respond(HttpStatusCode.InternalServerError, "model not found");

        var act = () => CreateSut().GetRecommendationAsync("q", []);

        var ex = (await act.Should().ThrowAsync<LlmProviderException>()).Which;
        ex.StatusCode.Should().Be(500);
        ex.IsTransientConnectionFailure.Should().BeFalse();
    }

    // ── Diary ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GenerateDiaryEntry_PostsSystemAndUser_WithoutJsonMode_ReturningTheContent()
    {
        _settings.Set(AppSettingKeys.DiarySystemInstruction, "diary system");
        _handler.Respond(HttpStatusCode.OK, Completion("Dear diary"));

        var text = await CreateSut().GenerateDiaryEntryAsync("Date: 2026-11-30", "gemma4:e4b");

        text.Should().Be("Dear diary");
        var body = _handler.Requests.Single().Json;
        body.EnumerateObject().Select(p => p.Name).Should().Equal("model", "messages", "stream");
        body.GetProperty("model").GetString().Should().Be("gemma4:e4b");
        body.GetProperty("stream").GetBoolean().Should().BeFalse();
        Messages(body).Should().Equal(("system", "diary system"), ("user", "Date: 2026-11-30"));
    }

    [Fact]
    public async Task GenerateDiaryEntry_NoModel_UsesWhisper_AndTheDefaultInstruction()
    {
        _handler.Respond(HttpStatusCode.OK, Completion("entry"));

        await CreateSut().GenerateDiaryEntryAsync("p");

        var body = _handler.Requests.Single().Json;
        body.GetProperty("model").GetString().Should().Be(Whisper);
        Messages(body)[0].Should().Be(("system", PromptDefaults.DiarySystemInstruction));
    }

    [Fact]
    public async Task GenerateDiaryEntry_NullContent_ReturnsEmpty()
    {
        _handler.Respond(HttpStatusCode.OK, Completion(null));

        var text = await CreateSut().GenerateDiaryEntryAsync("p");

        text.Should().BeEmpty();
    }

    [Fact]
    public async Task GenerateDiaryEntry_CallerCancellation_PropagatesOperationCanceled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _handler.Hang();

        var act = () => CreateSut().GenerateDiaryEntryAsync("p", cancellationToken: cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
