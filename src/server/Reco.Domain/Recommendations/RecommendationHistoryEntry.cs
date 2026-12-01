using Reco.Domain.Common;

namespace Reco.Domain.Recommendations;

/// <summary>
/// A track that was once recommended, kept so it is not suggested again.
/// </summary>
public sealed class RecommendationHistoryEntry : Entity<int>
{
    private RecommendationHistoryEntry(int id, TrackIdentity track, DateTimeOffset recordedAt)
        : base(id)
    {
        Track = track;
        RecordedAt = recordedAt;
    }

    /// <summary>Gets the recommended track.</summary>
    public TrackIdentity Track { get; }

    /// <summary>Gets when the recommendation was recorded.</summary>
    public DateTimeOffset RecordedAt { get; }

    /// <summary>
    /// Creates a history entry.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="track"/> is <see langword="null"/>.</exception>
    public static RecommendationHistoryEntry Create(int id, TrackIdentity track, DateTimeOffset recordedAt)
    {
        ArgumentNullException.ThrowIfNull(track);
        return new RecommendationHistoryEntry(id, track, recordedAt);
    }
}
