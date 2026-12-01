namespace Reco.Application.Recommendations.Models;

/// <summary>
/// The outcome of <see cref="TrackEnricher"/>: the annotated tracks in input order, and whether the
/// local library could not be read (every track is then a discovery suggestion). Owned by Phase 3B (#3).
/// </summary>
/// <param name="Tracks">The annotated tracks, in input order.</param>
/// <param name="LibraryUnavailable">Whether the local Clementine library was unavailable.</param>
public sealed record TrackEnrichmentResult(IReadOnlyList<EnrichedTrack> Tracks, bool LibraryUnavailable)
{
    /// <summary>The user-facing warning shown when <see cref="LibraryUnavailable"/> is <see langword="true"/>.</summary>
    public const string LibraryUnavailableMessage =
        "Your local library is currently unavailable. Showing all tracks as discovery suggestions.";
}
