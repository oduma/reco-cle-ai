using Reco.Domain.Recommendations;

namespace Reco.Application.Recommendations.Models;

/// <summary>
/// A suggested track annotated with its local-library status and album art. Produced by
/// <see cref="TrackEnricher"/>. Owned by Phase 3B (#3).
/// </summary>
/// <param name="Title">The track title.</param>
/// <param name="Artist">The artist name.</param>
/// <param name="Album">The album name, or <see langword="null"/> when unknown.</param>
/// <param name="InLocalLibrary">Whether the track matched a local Clementine library track.</param>
/// <param name="FilePath">The matched library file path, or <see langword="null"/>.</param>
/// <param name="DurationSeconds">The matched library duration in seconds, or <see langword="null"/>.</param>
/// <param name="AlbumArtUrl">The album art URL from the configured album-art provider (Deezer), or <see langword="null"/> when unavailable.</param>
public sealed record EnrichedTrack(
    string Title,
    string Artist,
    string? Album,
    bool InLocalLibrary,
    string? FilePath,
    double? DurationSeconds,
    string? AlbumArtUrl)
{
    /// <summary>Returns the <see cref="TrackIdentity"/> of this track (title, artist, album).</summary>
    public TrackIdentity ToTrackIdentity() => TrackIdentity.Create(Title, Artist, Album);
}
