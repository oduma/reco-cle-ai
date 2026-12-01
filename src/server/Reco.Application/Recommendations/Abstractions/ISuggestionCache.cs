using Reco.Domain.Recommendations;

namespace Reco.Application.Recommendations.Abstractions;

/// <summary>
/// Short-lived, process-local memory of local-library tracks already returned, so repeated prompts
/// surface fresh tracks. Keyed by <see cref="TrackIdentity.CacheKey"/>. Implemented and consumed by Phase 3B (#3).
/// </summary>
/// <remarks>
/// Synchronous by design (in-memory, no I/O). The time-to-live is supplied by the caller from
/// <c>RECOMMENDATION_SUGGESTION_CACHE_MINUTES</c> via the settings reader, and expiry is measured with
/// <see cref="Common.Abstractions.IDateTimeProvider"/>.
/// </remarks>
public interface ISuggestionCache
{
    /// <summary>Returns whether <paramref name="track"/> was marked and has not expired yet. Phase 3B (#3).</summary>
    bool WasRecentlySuggested(TrackIdentity track);

    /// <summary>
    /// Marks <paramref name="tracks"/> as suggested now, expiring after <paramref name="timeToLive"/>,
    /// and evicts expired entries. Phase 3B (#3).
    /// </summary>
    void MarkAsSuggested(IEnumerable<TrackIdentity> tracks, TimeSpan timeToLive);
}
