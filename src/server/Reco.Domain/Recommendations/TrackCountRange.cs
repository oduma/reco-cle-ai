using Reco.Domain.Common;

namespace Reco.Domain.Recommendations;

/// <summary>
/// The inclusive range of tracks a recommendation response must contain.
/// </summary>
public sealed class TrackCountRange : ValueObject
{
    private TrackCountRange(int minTracks, int maxTracks)
    {
        MinTracks = minTracks;
        MaxTracks = maxTracks;
    }

    /// <summary>Gets the minimum number of tracks.</summary>
    public int MinTracks { get; }

    /// <summary>Gets the maximum number of tracks.</summary>
    public int MaxTracks { get; }

    /// <summary>
    /// Creates a range.
    /// </summary>
    /// <exception cref="DomainException">The minimum is below 1 or the maximum is below the minimum.</exception>
    public static TrackCountRange Create(int minTracks, int maxTracks)
    {
        if (minTracks < 1)
        {
            throw new DomainException($"Minimum track count must be at least 1, but was {minTracks}.");
        }

        if (maxTracks < minTracks)
        {
            throw new DomainException(
                $"Maximum track count ({maxTracks}) must not be less than the minimum ({minTracks}).");
        }

        return new TrackCountRange(minTracks, maxTracks);
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return MinTracks;
        yield return MaxTracks;
    }
}
