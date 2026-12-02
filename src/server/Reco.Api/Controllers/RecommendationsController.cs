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
/// Invalid input rejected by the domain (e.g. an unknown chat mode) maps to <c>400 { error }</c> (Epic #65 FR-7).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class RecommendationsController(ISender sender, ILogger<RecommendationsController> logger) : ControllerBase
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
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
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
    /// Maps the client-reported tracks, silently capping untrusted input: items with a blank title or artist
    /// are skipped, at most the first 50 valid items are kept and each field is trimmed then cut to 200
    /// characters. Returns <see langword="null"/> when nothing valid remains.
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

            if (item is null || string.IsNullOrWhiteSpace(item.Title) || string.IsNullOrWhiteSpace(item.Artist))
            {
                continue;
            }

            tracks.Add(TrackIdentity.Create(Truncate(item.Title), Truncate(item.Artist), Truncate(item.Album)));
        }

        return tracks.Count == 0 ? null : tracks;
    }

    private static string? Truncate(string? value)
    {
        var trimmed = value?.Trim();
        return trimmed is { Length: > MaxActiveTrackFieldLength } ? trimmed[..MaxActiveTrackFieldLength] : trimmed;
    }
}
