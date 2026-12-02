using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reco.Api.DTOs;
using Reco.Application.SessionHistory.Commands;
using Reco.Application.SessionHistory.Models;
using Reco.Application.SessionHistory.Queries;
using Reco.Domain.SessionHistory;

namespace Reco.Api.Controllers;

/// <summary>
/// Thin MediatR dispatcher for the conversation memory endpoints under <c>api/session</c>
/// (Epic #3 FR-6). Routes, payloads and status codes are those of the pre-Phase-3B controller.
/// </summary>
[ApiController]
[Route("api/session")]
public class SessionController(ISender sender, ILogger<SessionController> logger) : ControllerBase
{
    private static readonly string InvalidEventTypeError =
        $"eventType must be one of: {string.Join(", ", SessionEventRequest.AllowedEventTypes)}";

    private const string InvalidTrackError =
        "title and artist are required and durationSeconds must not be negative.";

    [HttpPost("events")]
    public async Task<IActionResult> PostEvent(
        [FromBody] SessionEventRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new LogTrackEventCommand(
                request.EventType, request.Title, request.Artist, request.Album,
                request.DurationSeconds, request.Timestamp),
            cancellationToken);

        switch (result)
        {
            case LogTrackEventResult.InvalidEventType:
                return BadRequest(new { error = InvalidEventTypeError });
            case LogTrackEventResult.InvalidTrack:
                return BadRequest(new { error = InvalidTrackError });
            default:
                logger.LogInformation(
                    "[Session] Track event logged | type: {EventType} | track: {Title} · {Artist}",
                    request.EventType, request.Title, request.Artist);
                return NoContent();
        }
    }

    [HttpGet("memory")]
    public async Task<IActionResult> GetMemory(CancellationToken cancellationToken)
    {
        var window = await sender.Send(new GetSessionMemoryQuery(), cancellationToken);
        return Ok(new { used = window.Used, total = window.Capacity });
    }

    [HttpDelete("memory")]
    public async Task<IActionResult> BustMemory(CancellationToken cancellationToken)
    {
        await sender.Send(new BustSessionMemoryCommand(), cancellationToken);
        logger.LogInformation("[Session] Memory busted for the active prompt set");
        return NoContent();
    }

    [HttpGet("history")]
    public async Task<ActionResult<SessionHistoryResponse>> GetHistory(CancellationToken cancellationToken)
    {
        var snapshot = await sender.Send(new GetSessionHistoryQuery(), cancellationToken);
        return Ok(new SessionHistoryResponse([.. snapshot.Turns.Select(ToDto)], snapshot.ActiveReplyId));
    }

    [HttpGet("reply/{replyId}/suggestions")]
    public async Task<IActionResult> GetSuggestions(int replyId, CancellationToken cancellationToken)
    {
        var enrichment = await sender.Send(new GetReplySuggestionsQuery(replyId), cancellationToken);
        if (enrichment is null)
            return NotFound(new { error = $"No suggestions found for reply {replyId}." });

        // The rewind endpoint never carried a notice (message is always null), as before Phase 3B.
        return Ok(new EnrichedSuggestionsResponse(TrackSuggestionMapper.ToSuggestions(enrichment.Tracks), null));
    }

    [HttpPost("active-reply")]
    public async Task<IActionResult> SetActiveReply(
        [FromBody] SetActiveReplyRequest request,
        CancellationToken cancellationToken)
    {
        var found = await sender.Send(new SetActiveReplyCommand(request.ReplyId), cancellationToken);
        return found
            ? NoContent()
            : NotFound(new { error = $"Active AI reply {request.ReplyId} not found." });
    }

    private static HistoryTurnDto ToDto(SessionHistoryTurn turn) => new(
        turn.EventType == SessionEventType.AiReply ? "model" : "user",
        turn.Text,
        turn.Timestamp,
        turn.EventId,
        turn.HasSuggestions,
        turn.Mood?.Name,
        turn.Mode.Value);
}
