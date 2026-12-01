// HTTP contract tests for POST /api/recommendations (Epic #3 FR-6, AC-11): camelCase wire shape of
// RecommendationResponse / TrackSuggestion, model validation, and the fixed { error } bodies for
// 429 / 502 / 500 that never echo provider payloads or secrets.

using System.Net;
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
        Factory.LastFm.GetAlbumArtUrlAsync(TrackIdentity.Create("Nightcall", "Kavinsky", "OutRun"), Arg.Any<CancellationToken>())
            .Returns("https://art.example/nightcall.jpg");

        var response = await PostPromptAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal("narrative", "suggestions", "message", "providerUsed", "usedFallback", "aiReplyEventId");
        json.GetProperty("narrative").GetString().Should().Be("Two tracks for a rainy night.");
        json.GetProperty("message").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        json.GetProperty("providerUsed").GetString().Should().Be("gemini");
        json.GetProperty("usedFallback").GetBoolean().Should().BeFalse();
        json.GetProperty("aiReplyEventId").GetInt32().Should().BePositive();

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
            .And.NotContain(ReasonicApiFactory.LastFmApiKey);
    }
}
