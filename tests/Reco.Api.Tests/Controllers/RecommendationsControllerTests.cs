using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute.ExceptionExtensions;
using Reco.Api.Controllers;
using Reco.Api.DTOs;
using Reco.Api.Services;

namespace Reco.Api.Tests.Controllers;

public class RecommendationsControllerTests
{
    private readonly IRecommendationOrchestrationService _orchestration =
        Substitute.For<IRecommendationOrchestrationService>();

    private readonly RecommendationsController _sut;

    public RecommendationsControllerTests()
    {
        _sut = new RecommendationsController(_orchestration, NullLogger<RecommendationsController>.Instance);
    }

    private static RecommendationRequest CreateRequest() => new(
        Prompt: "moody synthwave for a rainy night",
        Provider: "gemini",
        Mood: "Noir",
        LocationContext: "Lisbon, Portugal",
        WeatherContext: "Light rain",
        PromptSetName: "Default");

    private static RecommendationResponse CreateResponse() => new(
        Narrative: "Here are some tracks.",
        Suggestions: new[] { new TrackSuggestion("Nightcall", "Kavinsky", "OutRun") },
        Message: null,
        ProviderUsed: "gemini",
        UsedFallback: false,
        AiReplyEventId: 42);

    private void OrchestratorThrows(Exception exception) =>
        _orchestration
            .GetRecommendationsAsync(
                Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(exception);

    private static string? ErrorOf(ObjectResult result)
    {
        result.Value.Should().NotBeNull();
        var property = result.Value!.GetType().GetProperty("error");
        property.Should().NotBeNull("the error payload must expose an 'error' property");
        return property!.GetValue(result.Value) as string;
    }

    [Fact]
    public async Task Post_ValidRequest_ReturnsOkWithOrchestratorResponse()
    {
        var response = CreateResponse();
        _orchestration
            .GetRecommendationsAsync(
                Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(response);

        var actionResult = await _sut.Post(CreateRequest(), CancellationToken.None);

        var ok = actionResult.Result.Should().BeOfType<OkObjectResult>().Subject;
        ok.StatusCode.Should().Be(200);
        ok.Value.Should().BeSameAs(response);
    }

    [Fact]
    public async Task Post_ForwardsAllRequestFieldsAndCancellationToken()
    {
        var request = CreateRequest();
        using var cts = new CancellationTokenSource();
        var token = cts.Token;
        _orchestration
            .GetRecommendationsAsync(
                Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(CreateResponse());

        await _sut.Post(request, token);

        await _orchestration.Received(1).GetRecommendationsAsync(
            request.Prompt,
            request.Provider,
            request.Mood,
            request.LocationContext,
            request.WeatherContext,
            request.PromptSetName,
            token);
    }

    [Fact]
    public async Task Post_RateLimited_Returns429WithErrorPayload()
    {
        OrchestratorThrows(new HttpRequestException("rate limited", null, HttpStatusCode.TooManyRequests));

        var actionResult = await _sut.Post(CreateRequest(), CancellationToken.None);

        var result = actionResult.Result.Should().BeOfType<ObjectResult>().Subject;
        result.StatusCode.Should().Be(429);
        ErrorOf(result).Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Post_HttpErrorWithOtherStatus_Returns502WithErrorPayload()
    {
        OrchestratorThrows(new HttpRequestException("bad gateway", null, HttpStatusCode.BadGateway));

        var actionResult = await _sut.Post(CreateRequest(), CancellationToken.None);

        var result = actionResult.Result.Should().BeOfType<ObjectResult>().Subject;
        result.StatusCode.Should().Be(502);
        ErrorOf(result).Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Post_HttpErrorWithNullStatus_Returns502WithErrorPayload()
    {
        OrchestratorThrows(new HttpRequestException("connection refused"));

        var actionResult = await _sut.Post(CreateRequest(), CancellationToken.None);

        var result = actionResult.Result.Should().BeOfType<ObjectResult>().Subject;
        result.StatusCode.Should().Be(502);
        ErrorOf(result).Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Post_UnexpectedException_Returns500WithErrorPayload()
    {
        OrchestratorThrows(new InvalidOperationException("boom"));

        var actionResult = await _sut.Post(CreateRequest(), CancellationToken.None);

        var result = actionResult.Result.Should().BeOfType<ObjectResult>().Subject;
        result.StatusCode.Should().Be(500);
        ErrorOf(result).Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Post_OperationCanceled_IsRethrown()
    {
        OrchestratorThrows(new OperationCanceledException());

        var act = () => _sut.Post(CreateRequest(), CancellationToken.None);

        await act.Should().ThrowExactlyAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Post_TaskCanceled_IsRethrown()
    {
        OrchestratorThrows(new TaskCanceledException());

        var act = () => _sut.Post(CreateRequest(), CancellationToken.None);

        await act.Should().ThrowExactlyAsync<TaskCanceledException>();
    }
}
