using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute.ExceptionExtensions;
using Reco.Api.Controllers;
using Reco.Api.DTOs;
using Reco.Application.Recommendations.Models;
using Reco.Application.SessionHistory.Commands;
using Reco.Application.SessionHistory.Models;
using Reco.Application.SessionHistory.Queries;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;

namespace Reco.Api.Tests.Controllers;

public class SessionControllerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly ILogger<SessionController> _logger = Substitute.For<ILogger<SessionController>>();
    private readonly SessionController _sut;
    private readonly CancellationToken _ct = new CancellationTokenSource().Token;

    public SessionControllerTests() => _sut = new SessionController(_sender, _logger);

    private static string Json(object? value) => JsonSerializer.Serialize(value);

    private int LoggedInformation() => _logger.ReceivedCalls()
        .Count(call => call.GetMethodInfo().Name == nameof(ILogger.Log)
                       && (LogLevel)call.GetArguments()[0]! == LogLevel.Information);

    // ── POST events ──────────────────────────────────────────────────────────

    [Fact]
    public async Task PostEvent_Logged_Returns204_AndForwardsEveryField()
    {
        var timestamp = new DateTimeOffset(2026, 11, 30, 20, 15, 0, TimeSpan.Zero);
        _sender.Send(Arg.Any<LogTrackEventCommand>(), _ct).Returns(LogTrackEventResult.Logged);

        var result = await _sut.PostEvent(
            new SessionEventRequest("track-added", "Kavinsky", "OutRun", "Nightcall", 258.5, timestamp), _ct);

        result.Should().BeOfType<NoContentResult>();
        await _sender.Received(1).Send(
            new LogTrackEventCommand("track-added", "Nightcall", "Kavinsky", "OutRun", 258.5, timestamp), _ct);
        LoggedInformation().Should().Be(1);
    }

    [Fact]
    public async Task PostEvent_InvalidEventType_Returns400WithTheLegacyError()
    {
        _sender.Send(Arg.Any<LogTrackEventCommand>(), _ct).Returns(LogTrackEventResult.InvalidEventType);

        var result = await _sut.PostEvent(new SessionEventRequest("user-chat", "A", null, "T", null, null), _ct);

        Json(result.Should().BeOfType<BadRequestObjectResult>().Subject.Value)
            .Should().Be(Json(new { error = "eventType must be one of: track-added, track-youtube" }));
        LoggedInformation().Should().Be(0);
    }

    [Fact]
    public async Task PostEvent_InvalidTrack_Returns400WithError()
    {
        _sender.Send(Arg.Any<LogTrackEventCommand>(), _ct).Returns(LogTrackEventResult.InvalidTrack);

        var result = await _sut.PostEvent(new SessionEventRequest("track-youtube", "A", null, "T", -1, null), _ct);

        Json(result.Should().BeOfType<BadRequestObjectResult>().Subject.Value)
            .Should().Be(Json(new { error = "title and artist are required and durationSeconds must not be negative." }));
        LoggedInformation().Should().Be(0);
    }

    // ── memory ───────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(3, 25)]
    [InlineData(0, 0)]
    public async Task GetMemory_Returns200WithUsedAndTotal(int used, int capacity)
    {
        _sender.Send(Arg.Any<GetSessionMemoryQuery>(), _ct).Returns(MemoryWindow.Create(used, capacity));

        var result = await _sut.GetMemory(_ct);

        Json(result.Should().BeOfType<OkObjectResult>().Subject.Value).Should().Be(Json(new { used, total = capacity }));
    }

    [Fact]
    public async Task BustMemory_SendsTheCommand_AndReturns204()
    {
        var result = await _sut.BustMemory(_ct);

        result.Should().BeOfType<NoContentResult>();
        await _sender.Received(1).Send(Arg.Any<BustSessionMemoryCommand>(), _ct);
        LoggedInformation().Should().Be(1);
    }

    // ── history ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetHistory_Returns200_MappingRolesMoodsModesAndActiveReply()
    {
        var t1 = new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);
        var t2 = t1.AddSeconds(5);
        var t3 = t1.AddMinutes(1);
        _sender.Send(Arg.Any<GetSessionHistoryQuery>(), _ct).Returns(new SessionHistorySnapshot(
            [
                SessionHistoryTurn.Create(1, SessionEventType.UserChat, "jazz", t1, false, Mood.Poetic),
                SessionHistoryTurn.Create(2, SessionEventType.AiReply, "Here is jazz", t2, true, null),
                SessionHistoryTurn.Create(3, SessionEventType.UserChat, "more", t3, false, null, ChatMode.Discuss),
                SessionHistoryTurn.Create(4, SessionEventType.AiReply, "Let's talk", t3.AddSeconds(2), false, null, ChatMode.Discuss),
            ],
            2));

        var result = await _sut.GetHistory(_ct);

        Json(result.Result.Should().BeOfType<OkObjectResult>().Subject.Value).Should().Be(Json(new SessionHistoryResponse(
            [
                new HistoryTurnDto("user", "jazz", t1, 1, false, "poetic", "recommend"),
                new HistoryTurnDto("model", "Here is jazz", t2, 2, true, null, "recommend"),
                new HistoryTurnDto("user", "more", t3, 3, false, null, "discuss"),
                new HistoryTurnDto("model", "Let's talk", t3.AddSeconds(2), 4, false, null, "discuss"),
            ],
            2)));
    }

    [Fact]
    public async Task GetHistory_Empty_Returns200WithNoTurnsAndNullActiveReply()
    {
        _sender.Send(Arg.Any<GetSessionHistoryQuery>(), _ct).Returns(new SessionHistorySnapshot([], null));

        var result = await _sut.GetHistory(_ct);

        Json(result.Result.Should().BeOfType<OkObjectResult>().Subject.Value)
            .Should().Be(Json(new SessionHistoryResponse([], null)));
    }

    // ── reply suggestions ────────────────────────────────────────────────────

    [Fact]
    public async Task GetSuggestions_Unknown_Returns404WithTheLegacyError()
    {
        _sender.Send(new GetReplySuggestionsQuery(99), _ct).Returns((TrackEnrichmentResult?)null);

        var result = await _sut.GetSuggestions(99, _ct);

        Json(result.Should().BeOfType<NotFoundObjectResult>().Subject.Value)
            .Should().Be(Json(new { error = "No suggestions found for reply 99." }));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetSuggestions_Found_Returns200WithMappedTracks_AndAlwaysANullMessage(bool libraryUnavailable)
    {
        _sender.Send(new GetReplySuggestionsQuery(5), _ct).Returns(new TrackEnrichmentResult(
            [new EnrichedTrack("Nightcall", "Kavinsky", "OutRun", true, "/m/n.mp3", 258.5, "https://art/n.jpg")],
            libraryUnavailable));

        var result = await _sut.GetSuggestions(5, _ct);

        Json(result.Should().BeOfType<OkObjectResult>().Subject.Value).Should().Be(Json(new EnrichedSuggestionsResponse(
            [new TrackSuggestion("Nightcall", "Kavinsky", "OutRun", true, "/m/n.mp3", "https://art/n.jpg", 258.5)],
            null)));
    }

    // ── active reply ─────────────────────────────────────────────────────────

    [Fact]
    public async Task SetActiveReply_Found_Returns204()
    {
        _sender.Send(new SetActiveReplyCommand(12), _ct).Returns(true);

        var result = await _sut.SetActiveReply(new SetActiveReplyRequest(12), _ct);

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task SetActiveReply_NotFound_Returns404WithTheLegacyError()
    {
        _sender.Send(new SetActiveReplyCommand(12), _ct).Returns(false);

        var result = await _sut.SetActiveReply(new SetActiveReplyRequest(12), _ct);

        Json(result.Should().BeOfType<NotFoundObjectResult>().Subject.Value)
            .Should().Be(Json(new { error = "Active AI reply 12 not found." }));
    }

    [Fact]
    public async Task Cancellation_IsRethrown()
    {
        _sender.Send(Arg.Any<GetSessionHistoryQuery>(), _ct).ThrowsAsync(new OperationCanceledException());

        var act = () => _sut.GetHistory(_ct);

        await act.Should().ThrowExactlyAsync<OperationCanceledException>();
    }
}
