using System.ComponentModel.DataAnnotations;

namespace Reco.Api.DTOs;

/// <param name="Mode"><c>recommend</c> (default when omitted or blank) or <c>discuss</c>; anything else is a 400.</param>
/// <param name="ActiveTracks">
/// The tracks the client currently displays, used by Discuss mode when the session has no stored suggestions.
/// Items with a blank title or artist are skipped; at most 50 items and 200 characters per field are kept.
/// </param>
public record RecommendationRequest(
    [Required][MinLength(1)] string Prompt,
    string? Provider,
    string? Mood,
    string? LocationContext,
    string? WeatherContext,
    string? PromptSetName,
    string? Mode = null,
    IReadOnlyList<ActiveTrackDto>? ActiveTracks = null
);

/// <summary>One track the client reports as displayed in the suggestions panel (Discuss mode context).</summary>
public record ActiveTrackDto(string? Title, string? Artist, string? Album);
