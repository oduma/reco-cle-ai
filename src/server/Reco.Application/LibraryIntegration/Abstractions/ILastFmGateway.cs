using Reco.Domain.Recommendations;

namespace Reco.Application.LibraryIntegration.Abstractions;

/// <summary>
/// Last.fm album-art lookup port. Implemented and consumed by Phase 3B (#3).
/// </summary>
public interface ILastFmGateway
{
    /// <summary>
    /// Returns the album art URL for <paramref name="track"/>, or <see langword="null"/> when art is
    /// unavailable or the call fails. Never throws except on cancellation. Phase 3B (#3).
    /// </summary>
    Task<string?> GetAlbumArtUrlAsync(TrackIdentity track, CancellationToken cancellationToken = default);
}
