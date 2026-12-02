// HTTP contract tests for POST /api/recommendations (Epic #3 FR-6, AC-11): camelCase wire shape of
// RecommendationResponse / TrackSuggestion, model validation, and the fixed { error } bodies for
// 429 / 502 / 500 that never echo provider payloads or secrets.

using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NSubstitute.ExceptionExtensions;
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Domain.LibraryIntegration;
using Reco.Domain.Recommendations;

namespace Reco.Api.Tests.Controllers;

public sealed class RecommendationsHttpTests : HttpTestBase
{
    private const string Url = "/api/recommendations";
    private const string ProviderSecretPayload = "{\"error\":{\"message\":\"quota for key AIzaSyLEAKED\"}}";

    private static LlmRecommendationResult Answer() => new(
        "Two tracks for a rainy night.",
        [TrackIdentity.Create("Nightcall", "Kavinsky", "OutRun"), TrackIdentity.Create("Tech Noir", "Gunship")]);

    private void GeminiReturns(LlmRecommendationResult result) =>
        Factory.Gemini.GetRecommendationAsync(default!, default!, default, default, default).ReturnsForAnyArgs(result);

    private void GeminiThrows(Exception exception) =>
        Factory.Gemini.GetRecommendationAsync(default!, default!, default, default, default).ThrowsAsyncForAnyArgs(exception);

    private Task<HttpResponseMessage> PostPromptAsync(string? provider = null) =>
        PostJsonAsync(Url, new { prompt = "moody synthwave", provider });

    [Fact]
    public async Task Post_Returns200_WithTheLegacyCamelCaseShape_LibraryMatchAndAlbumArt()
    {
        GeminiReturns(Answer());
        Factory.ClementineLibrary.LoadInventoryAsync(default).ReturnsForAnyArgs(
            [LocalTrackRecord.Create(TrackIdentity.Create("Nightcall", "Kavinsky", "OutRun"), "/music/nightcall.mp3", 258)]);
        Factory.AlbumArt.GetAlbumArtUrlsAsync(
                Arg.Is<IReadOnlyList<TrackIdentity>>(tracks => tracks.SequenceEqual(new[]
                {
                    TrackIdentity.Create("Nightcall", "Kavinsky", "OutRun"),
                    TrackIdentity.Create("Tech Noir", "Gunship"),
                })),
                Arg.Any<CancellationToken>())
            .Returns((IReadOnlyList<string?>)["https://art.example/nightcall.jpg", null]);

        var response = await PostPromptAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal(
            "narrative", "suggestions", "message", "providerUsed", "usedFallback", "aiReplyEventId", "mode");
        json.GetProperty("narrative").GetString().Should().Be("Two tracks for a rainy night.");
        json.GetProperty("message").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        json.GetProperty("providerUsed").GetString().Should().Be("gemini");
        json.GetProperty("usedFallback").GetBoolean().Should().BeFalse();
        json.GetProperty("aiReplyEventId").GetInt32().Should().BePositive();
        json.GetProperty("mode").GetString().Should().Be("recommend");

        var tracks = json.GetProperty("suggestions").EnumerateArray().ToList();
        tracks.Should().HaveCount(2);
        PropertyNames(tracks[0]).Should().Equal(
            "title", "artist", "album", "inLocalLibrary", "filePath", "albumArtUrl", "durationSeconds");
        tracks[0].GetProperty("title").GetString().Should().Be("Nightcall");
        tracks[0].GetProperty("inLocalLibrary").GetBoolean().Should().BeTrue();
        tracks[0].GetProperty("filePath").GetString().Should().Be("/music/nightcall.mp3");
        tracks[0].GetProperty("albumArtUrl").GetString().Should().Be("https://art.example/nightcall.jpg");
        tracks[0].GetProperty("durationSeconds").GetDouble().Should().Be(258);
        tracks[1].GetProperty("inLocalLibrary").GetBoolean().Should().BeFalse();
        tracks[1].GetProperty("album").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        tracks[1].GetProperty("albumArtUrl").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        await Factory.AlbumArt.ReceivedWithAnyArgs(1).GetAlbumArtUrlsAsync(default!, default);
    }

    [Fact]
    public async Task Post_LibraryUnavailable_Returns200_WithTheLegacyNotice()
    {
        GeminiReturns(Answer());
        Factory.ClementineLibrary.LoadInventoryAsync(default).ThrowsAsyncForAnyArgs(new IOException("db locked"));

        var json = await ReadJsonAsync(await PostPromptAsync());

        json.GetProperty("message").GetString().Should()
            .Be("Your local library is currently unavailable. Showing all tracks as discovery suggestions.");
    }

    [Fact]
    public async Task Post_InnerWhisper_IsAnsweredByOllama()
    {
        Factory.Ollama.GetRecommendationAsync(default!, default!, default, default, default).ReturnsForAnyArgs(Answer());

        var json = await ReadJsonAsync(await PostPromptAsync("inner-whisper"));

        json.GetProperty("providerUsed").GetString().Should().Be("inner-whisper");
        json.GetProperty("usedFallback").GetBoolean().Should().BeFalse();
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"prompt\":\"\"}")]
    public async Task Post_MissingOrEmptyPrompt_Returns400ValidationProblem(string body)
    {
        var response = await Client.PostAsync(Url, new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        await ShouldBeValidationProblemAsync(response, "Prompt");
    }

    [Fact]
    public async Task Post_RateLimited_Returns429WithTheFixedError()
    {
        GeminiThrows(new LlmProviderException("Gemini", ProviderSecretPayload, 429));

        var response = await PostPromptAsync();

        (await ShouldBeErrorAsync(response, HttpStatusCode.TooManyRequests))
            .Should().Be("The AI service is busy right now. Please wait a moment and try again.");
    }

    [Theory]
    [InlineData(500)]
    [InlineData(null)]
    public async Task Post_ProviderFailure_Returns502WithTheFixedError(int? status)
    {
        GeminiThrows(new LlmProviderException("Gemini", ProviderSecretPayload, status, status is null,
            new HttpRequestException(ProviderSecretPayload)));

        var response = await PostPromptAsync();

        (await ShouldBeErrorAsync(response, HttpStatusCode.BadGateway))
            .Should().Be("The AI service is temporarily unavailable. Please try again.");
    }

    [Fact]
    public async Task Post_UnexpectedFailure_Returns500WithTheFixedError()
    {
        GeminiThrows(new InvalidOperationException(ProviderSecretPayload));

        var response = await PostPromptAsync();

        (await ShouldBeErrorAsync(response, HttpStatusCode.InternalServerError)).Should().Be("An unexpected error occurred.");
    }

    [Fact]
    public async Task Post_ErrorBodies_NeverContainProviderPayloadOrConfiguredKeys()
    {
        GeminiThrows(new LlmProviderException("Gemini", ProviderSecretPayload, 503));

        var body = await (await PostPromptAsync()).Content.ReadAsStringAsync();

        body.Should().NotContain("AIzaSyLEAKED")
            .And.NotContain(ReasonicApiFactory.GeminiApiKey)
            .And.NotContain(ReasonicApiFactory.LegacyAlbumArtKey);
    }

    // ── Chat mode (Epic #65 FR-7, AC-6, AC-10) ────────────────────────────────

    private Task<HttpResponseMessage> PostModeAsync(string mode, string? provider = null, object? activeTracks = null) =>
        PostJsonAsync(Url, new { prompt = "tell me about these", provider, mode, activeTracks });

    private string? LastGeminiPrompt() => Factory.Gemini.ReceivedCalls()
        .Where(c => c.GetMethodInfo().Name == nameof(Factory.Gemini.GetRecommendationAsync))
        .Select(c => (string?)c.GetArguments()[0])
        .LastOrDefault();

    private Task<int> SessionEventCountAsync() => Factory.QueryAsync(db => db.SessionEvents.AsNoTracking().CountAsync());

    [Fact]
    public async Task Post_Discuss_Returns200_WithNoSuggestionsNoMessageAndModeDiscuss_EvenWhenTheLlmReturnsTracks()
    {
        GeminiReturns(Answer());

        var response = await PostModeAsync("discuss");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.GetProperty("suggestions").GetArrayLength().Should().Be(0);
        json.GetProperty("message").ValueKind.Should().Be(JsonValueKind.Null);
        json.GetProperty("mode").GetString().Should().Be("discuss");
        json.GetProperty("narrative").GetString().Should().Be("Two tracks for a rainy night.");
        json.GetProperty("providerUsed").GetString().Should().Be("gemini");
        json.GetProperty("aiReplyEventId").GetInt32().Should().BePositive();
    }

    [Fact]
    public async Task Post_InvalidMode_Returns400WithTheDomainError_CallsNoLlm_AndWritesNoSessionEvents()
    {
        GeminiReturns(Answer());
        var before = await SessionEventCountAsync();

        var response = await PostModeAsync("invalid");

        (await ShouldBeErrorAsync(response, HttpStatusCode.BadRequest)).Should().Be("Unknown chat mode 'invalid'.");
        Factory.Gemini.ReceivedCalls().Should().BeEmpty();
        Factory.Ollama.ReceivedCalls().Should().BeEmpty();
        before.Should().Be(0);
        (await SessionEventCountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Post_DiscussOnInnerWhisper_TransientOllamaFailure_FallsBackToGemini()
    {
        Factory.Ollama.GetRecommendationAsync(default!, default!, default, default, default)
            .ThrowsAsyncForAnyArgs(new LlmProviderException("Ollama", "Ollama request failed.", null, true));
        GeminiReturns(Answer());

        var json = await ReadJsonAsync(await PostModeAsync("discuss", "inner-whisper"));

        json.GetProperty("providerUsed").GetString().Should().Be("gemini");
        json.GetProperty("usedFallback").GetBoolean().Should().BeTrue();
        json.GetProperty("mode").GetString().Should().Be("discuss");
        json.GetProperty("suggestions").GetArrayLength().Should().Be(0);
    }

    [Theory]
    [InlineData("inner-whisper")]
    [InlineData("inner-shout")]
    public async Task Post_DiscussOnALocalVoice_IsAnsweredByOllama(string provider)
    {
        Factory.Ollama.GetRecommendationAsync(default!, default!, default, default, default).ReturnsForAnyArgs(Answer());

        var json = await ReadJsonAsync(await PostModeAsync("discuss", provider));

        json.GetProperty("providerUsed").GetString().Should().Be(provider);
        json.GetProperty("usedFallback").GetBoolean().Should().BeFalse();
        json.GetProperty("mode").GetString().Should().Be("discuss");
        Factory.Gemini.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Post_DiscussWithoutStoredSuggestions_PutsTheCappedClientActiveTracksInThePrompt()
    {
        GeminiReturns(Answer());
        var longTitle = new string('x', 300);
        object[] activeTracks =
        [
            new { title = "Nightcall", artist = "Kavinsky", album = "OutRun" },
            new { title = " ", artist = "Skipped Artist" },
            new { title = longTitle, artist = "Long" },
            .. Enumerable.Range(0, 60).Select(i => new { title = $"Filler {i:00}", artist = "Filler" }),
        ];

        var response = await PostModeAsync("discuss", activeTracks: activeTracks);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var prompt = LastGeminiPrompt();
        prompt.Should().Contain("Kavinsky — Nightcall (OutRun)")
            .And.Contain("Long — " + new string('x', 200))
            .And.NotContain(new string('x', 201))
            .And.NotContain("Skipped Artist")
            .And.Contain("Filler — Filler 47")
            .And.NotContain("Filler 48");
    }
}
