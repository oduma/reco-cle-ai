using Reco.Domain.Recommendations;

namespace Reco.Application.Recommendations.Abstractions;

/// <summary>
/// Persistence port for the permanent no-repeat history (<c>recommendation_history</c>, Phase 17).
/// It is never soft-deleted and survives memory busts, so it is segregated from
/// <see cref="SessionHistory.Abstractions.ISessionHistoryRepository"/>. Implemented and consumed by Phase 3B (#3).
/// </summary>
public interface IRecommendationHistoryRepository
{
    /// <summary>
    /// Appends transient entries (created with id <c>0</c>) in the given order; an empty sequence is a
    /// no-op. Phase 3B (#3).
    /// </summary>
    Task AppendAsync(IEnumerable<RecommendationHistoryEntry> entries, CancellationToken cancellationToken = default);

    /// <summary>Returns at most <paramref name="limit"/> entries, newest first. Phase 3B (#3).</summary>
    Task<IReadOnlyList<RecommendationHistoryEntry>> GetRecentAsync(int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the oldest entries so that at most <paramref name="maxRows"/> remain
    /// (<c>RECOMMENDATION_HISTORY_MAX_ROWS</c>). Phase 3B (#3).
    /// </summary>
    Task TrimAsync(int maxRows, CancellationToken cancellationToken = default);
}
