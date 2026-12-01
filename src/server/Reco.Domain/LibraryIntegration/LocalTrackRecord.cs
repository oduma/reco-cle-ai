using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.LibraryIntegration;

/// <summary>
/// A track found in the local Clementine library.
/// </summary>
public sealed class LocalTrackRecord : ValueObject
{
    private LocalTrackRecord(TrackIdentity track, string? filePath, double? durationSeconds)
    {
        Track = track;
        FilePath = filePath;
        DurationSeconds = durationSeconds;
    }

    /// <summary>Gets the track identity.</summary>
    public TrackIdentity Track { get; }

    /// <summary>Gets the file path (verbatim), or <see langword="null"/> when unknown.</summary>
    public string? FilePath { get; }

    /// <summary>Gets the duration in seconds, or <see langword="null"/> when unknown.</summary>
    public double? DurationSeconds { get; }

    /// <summary>
    /// Creates a library track record. A blank path becomes <see langword="null"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="track"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException">The duration is negative or NaN.</exception>
    public static LocalTrackRecord Create(TrackIdentity track, string? filePath, double? durationSeconds)
    {
        ArgumentNullException.ThrowIfNull(track);

        if (durationSeconds is { } duration && !(duration >= 0))
        {
            throw new DomainException($"Track duration must be non-negative, but was {duration}.");
        }

        return new LocalTrackRecord(track, string.IsNullOrWhiteSpace(filePath) ? null : filePath, durationSeconds);
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Track;
        yield return FilePath;
        yield return DurationSeconds;
    }
}
