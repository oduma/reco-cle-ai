using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute.ExceptionExtensions;
using Reco.Api.Controllers;
using Reco.Api.DTOs;
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.Recommendations.Commands;
using Reco.Application.Recommendations.Models;
using Reco.Domain.Recommendations;

namespace Reco.Api.Tests.Controllers;

public class RecommendationsControllerTests
{
    private const string Secret = "AIzaSy-super-secret-provider-key";

    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly ILogger<RecommendationsController> _logger = Substitute.For<ILogger<RecommendationsController>>();
    private readonly RecommendationsController _sut;
    private readonly CancellationToken _ct = new CancellationTokenSource().Token;

    public RecommendationsControllerTests() => _sut = new RecommendationsController(_sender, _logger);

    private static RecommendationRequest CreateRequest() => new(
        Prompt: "moody synthwave for a rainy night",
        Provider: "inner-shout",
        Mood: "noir",
        LocationContext: "Lisbon, Portugal",
        WeatherContext: "Light rain",
        PromptSetName: "Night drive");

    private void SenderThrows(Exception exception) =>
        _sender.Send(Arg.Any<GetRecommendationsCommand>(), Arg.Any<CancellationToken>()).ThrowsAsync(exception);

    private static string Json(object? value) => JsonSerializer.Serialize(value);

    private int LoggedAt(LogLevel level) => _logger.ReceivedCalls()
        .Count(call => call.GetMethodInfo().Name == nameof(ILogger.Log) && (LogLevel)call.GetArguments()[0]! == level);

    private IEnumerable<string> LoggedText() => _logger.ReceivedCalls()
        .Where(call => call.GetMethodInfo().Name == nameof(ILogger.Log))
        .Select(call => $"{call.GetArguments()[2]} {call.GetArguments()[3]}");

    [Fact]
    public async Task Post_Success_Returns200_WithEveryResultFieldMappedToTheLegacyResponse()
    {
        var result = new GetRecommendationsResult(
            "Here are some tracks.",
            [
                new EnrichedTrack("Nightcall", "Kavinsky", "OutRun", true, "/music/nightcall.mp3", 258.5, "https://art/1.jpg"),
                new EnrichedTrack("Tech Noir", "Gunship", null, false, null, null, null),
            ],
            "Your local library is currently unavailable. Showing all tracks as discovery suggestions.",
            ProviderPreference.Gemini,
            UsedFallback: true,
            AiReplyEventId: 42,
            Mode: ChatMode.Recommend);
        _sender.Send(Arg.Any<GetRecommendationsCommand>(), _ct).Returns(result);

        var actionResult = await _sut.Post(CreateRequest(), _ct);

        var ok = actionResult.Result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeOfType<RecommendationResponse>();
        Json(ok.Value).Should().Be(Json(new RecommendationResponse(
            "Here are some tracks.",
            [
                new TrackSuggestion("Nightcall", "Kavinsky", "OutRun", true, "/music/nightcall.mp3", "https://art/1.jpg", 258.5),
                new TrackSuggestion("Tech Noir", "Gunship", null, false, null, null, null),
            ],
            "Your local library is currently unavailable. Showing all tracks as discovery suggestions.",
            "gemini",
            true,
            42)));
    }

    [Fact]
    public async Task Post_ForwardsEveryRequestFieldAndTheCancellationToken()
    {
        _sender.Send(Arg.Any<GetRecommendationsCommand>(), _ct)
            .Returns(new GetRecommendationsResult("ok", [], null, ProviderPreference.InnerShout, false, 7, ChatMode.Recommend));

        var actionResult = await _sut.Post(CreateRequest(), _ct);

        Json(actionResult.Result.Should().BeOfType<OkObjectResult>().Subject.Value)
            .Should().Be(Json(new RecommendationResponse("ok", [], null, "inner-shout", false, 7)));
        await _sender.Received(1).Send(
            new GetRecommendationsCommand(
                "moody synthwave for a rainy night", "inner-shout", "noir", "Night drive", "Lisbon, Portugal", "Light rain"),
            _ct);
    }

    [Fact]
    public async Task Post_RateLimited_Returns429WithFixedErrorPayload_AndLogsWarning()
    {
        SenderThrows(new LlmProviderException("Gemini", $"Gemini rate limit exceeded {Secret}", 429));

        var actionResult = await _sut.Post(CreateRequest(), _ct);

        var obj = actionResult.Result.Should().BeOfType<ObjectResult>().Subject;
        obj.StatusCode.Should().Be(429);
        Json(obj.Value).Should().Be(Json(new { error = "The AI service is busy right now. Please wait a moment and try again." }));
        LoggedAt(LogLevel.Warning).Should().Be(1);
        LoggedText().Should().NotContain(t => t.Contains(Secret));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(null)]
    public async Task Post_OtherProviderFailure_Returns502WithFixedErrorPayload_AndNeverLeaksTheInnerException(int? status)
    {
        SenderThrows(new LlmProviderException(
            "Ollama", "Ollama request failed.", status, status is null,
            new HttpRequestException($"provider body {Secret}")));

        var actionResult = await _sut.Post(CreateRequest(), _ct);

        var obj = actionResult.Result.Should().BeOfType<ObjectResult>().Subject;
        obj.StatusCode.Should().Be(502);
        Json(obj.Value).Should().Be(Json(new { error = "The AI service is temporarily unavailable. Please try again." }));
        LoggedAt(LogLevel.Error).Should().Be(1);
        LoggedText().Should().NotContain(t => t.Contains(Secret));
    }

    [Fact]
    public async Task Post_UnexpectedException_Returns500WithFixedErrorPayload_AndLogsError()
    {
        SenderThrows(new InvalidOperationException($"boom {Secret}"));

        var actionResult = await _sut.Post(CreateRequest(), _ct);

        var obj = actionResult.Result.Should().BeOfType<ObjectResult>().Subject;
        obj.StatusCode.Should().Be(500);
        Json(obj.Value).Should().Be(Json(new { error = "An unexpected error occurred." }));
        Json(obj.Value).Should().NotContain(Secret);
        LoggedAt(LogLevel.Error).Should().Be(1);
    }

    [Fact]
    public async Task Post_OperationCanceled_IsRethrown()
    {
        SenderThrows(new OperationCanceledException());

        var act = () => _sut.Post(CreateRequest(), _ct);

        await act.Should().ThrowExactlyAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Post_TaskCanceled_IsRethrown()
    {
        SenderThrows(new TaskCanceledException());

        var act = () => _sut.Post(CreateRequest(), _ct);

        await act.Should().ThrowExactlyAsync<TaskCanceledException>();
    }
}
