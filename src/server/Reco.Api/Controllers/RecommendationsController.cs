using System.Text.RegularExpressions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reco.Api.DTOs;
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.Recommendations.Commands;
using Reco.Application.Recommendations.Models;
using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Api.Controllers;

/// <summary>
/// Thin MediatR dispatcher for <c>POST /api/recommendations</c> (Epic #3 FR-6). Provider failures map to
/// fixed, user-safe <c>{ error }</c> messages: no provider payload, status detail or secret reaches the client.
/// An unknown chat mode is rejected at the boundary with <c>400 { error }</c> (Epic #65 FR-7).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public partial class RecommendationsController(ISender sender, ILogger<RecommendationsController> logger) : ControllerBase
{
    private const string RateLimitedError = "The AI service is busy right now. Please wait a moment and try again.";
    private const string ProviderUnavailableError = "The AI service is temporarily unavailable. Please try again.";
    private const string UnexpectedError = "An unexpected error occurred.";
    private const int MaxActiveTracks = 50;
    private const int MaxActiveTrackFieldLength = 200;

    [HttpPost]
    public async Task<ActionResult<RecommendationResponse>> Post(
        [FromBody] RecommendationRequest request,
        CancellationToken cancellationToken)
    {
        // The chat mode is validated at the boundary so only client input maps to 400; a DomainException raised
        // later inside the handler is a server-side fault and keeps the logged 500 path below.
        try
        {
            ChatMode.From(request.Mode);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }

        try
        {
            var result = await sender.Send(
                new GetRecommendationsCommand(
                    request.Prompt,
                    request.Provider,
                    request.Mood,
                    request.PromptSetName,
                    request.LocationContext,
                    request.WeatherContext,
                    request.Mode,
                    ToActiveTracks(request.ActiveTracks)),
                cancellationToken);
            return Ok(ToResponse(result));
        }
        catch (LlmProviderException ex) when (ex.IsRateLimited)
        {
            logger.LogWarning("{Provider} rate limit hit on recommendations request", ex.ProviderName);
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = RateLimitedError });
        }
        catch (LlmProviderException ex)
        {
            // Only the gateway's own sanitized message is logged; the inner transport exception is not.
            logger.LogError(
                "{Provider} unavailable for recommendations request (status {StatusCode}): {Reason}",
                ex.ProviderName, ex.StatusCode, ex.Message);
            return StatusCode(StatusCodes.Status502BadGateway, new { error = ProviderUnavailableError });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Unexpected error processing recommendations request");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = UnexpectedError });
        }
    }

    private static RecommendationResponse ToResponse(GetRecommendationsResult result) => new(
        result.Narrative,
        TrackSuggestionMapper.ToSuggestions(result.Tracks),
        result.Message,
        result.ProviderUsed.Value,
        result.UsedFallback,
        result.AiReplyEventId,
        result.Mode.Value);

    /// <summary>
    /// Maps the client-reported tracks, silently capping untrusted input: each field has control characters
    /// and line breaks collapsed to single spaces (so a value cannot break out of its prompt line), is trimmed
    /// and cut to 200 characters; items left with a blank title or artist are skipped and at most the first 50
    /// valid items are kept. Returns <see langword="null"/> when nothing valid remains.
    /// </summary>
    private static List<TrackIdentity>? ToActiveTracks(IReadOnlyList<ActiveTrackDto>? items)
    {
        List<TrackIdentity> tracks = [];
        foreach (var item in items ?? [])
        {
            if (tracks.Count == MaxActiveTracks)
            {
                break;
            }

            if (item is null)
            {
                continue;
            }

            var title = Sanitize(item.Title);
            var artist = Sanitize(item.Artist);
            if (title.Length == 0 || artist.Length == 0)
            {
                continue;
            }

            tracks.Add(TrackIdentity.Create(title, artist, Sanitize(item.Album)));
        }

        return tracks.Count == 0 ? null : tracks;
    }

    private static string Sanitize(string? value)
    {
        var collapsed = ControlOrWhitespaceRun().Replace(value ?? string.Empty, " ").Trim();
        return collapsed.Length > MaxActiveTrackFieldLength ? collapsed[..MaxActiveTrackFieldLength] : collapsed;
    }

    // Control, format and line/paragraph separators plus whitespace; not \p{C} as a whole, whose surrogate
    // category would blank out emoji and other non-BMP characters in real titles.
    [GeneratedRegex(@"[\p{Cc}\p{Cf}\p{Zl}\p{Zp}\s]+")]
    private static partial Regex ControlOrWhitespaceRun();
}
