using Reco.Application.Common.Abstractions;
using Reco.Application.Recommendations.Models;
using Reco.Domain.Recommendations;

namespace Reco.Application.Recommendations.Commands;

/// <summary>
/// Asks the selected AI voice for recommendations, logs the exchange in the prompt set's session and
/// annotates the suggested tracks with local library status and album art (Epic #3 FR-1).
/// </summary>
/// <param name="Prompt">The user's prompt (validated non-blank at the API boundary).</param>
/// <param name="Provider"><c>gemini</c> (default), <c>inner-whisper</c> or <c>inner-shout</c>.</param>
/// <param name="Mood">The mood name (case-insensitive); null, blank, normal or unknown adds no annotation.</param>
/// <param name="PromptSetName">An explicit prompt set; when blank or not found the active set is used.</param>
/// <param name="LocationContext">Browser-resolved location sentence, or <see langword="null"/>.</param>
/// <param name="WeatherContext">Browser-resolved weather sentence, or <see langword="null"/>.</param>
/// <param name="Mode"><c>recommend</c> (default when null or blank) or <c>discuss</c>; anything else is rejected.</param>
/// <param name="ActiveTracks">
/// The tracks the client reports as displayed; used by Discuss mode only when the session has no stored
/// suggestions for its active reply (or the prompt set does not use a session).
/// </param>
public sealed record GetRecommendationsCommand(
    string Prompt,
    string? Provider = null,
    string? Mood = null,
    string? PromptSetName = null,
    string? LocationContext = null,
    string? WeatherContext = null,
    string? Mode = null,
    IReadOnlyList<TrackIdentity>? ActiveTracks = null) : ICommand<GetRecommendationsResult>;
