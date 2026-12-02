using Reco.Domain.Recommendations;

namespace Reco.Application.LibraryIntegration.Abstractions;

/// <summary>
/// Provider-agnostic batch album-art lookup port. Epic #83 (FR-3.1).
/// </summary>
public interface IAlbumArtGateway
{
    /// <summary>
    /// Returns the album art URL (or <see langword="null"/> when unavailable or on failure)
    /// for each track in <paramref name="tracks"/>, preserving order.
    /// Never throws except on invalid arguments or caller cancellation.
    /// </summary>
    Task<IReadOnlyList<string?>> GetAlbumArtUrlsAsync(
        IReadOnlyList<TrackIdentity> tracks,
        CancellationToken cancellationToken = default);
}
