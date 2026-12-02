using System.Collections.Concurrent;
using Reco.Domain.Recommendations;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Process-wide (Singleton) album-art lookup results for <see cref="DeezerAlbumArtGateway"/> (Epic #83 FR-4.1),
/// keyed case-insensitively by <c>"{Artist}|{Title}"</c> (the album is intentionally not part of the key).
/// A <see langword="null"/> value means "looked up, no art found".
/// </summary>
internal sealed class AlbumArtCache
{
    private readonly ConcurrentDictionary<string, string?> _entries = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Returns whether <paramref name="track"/> has been looked up, and its (possibly null) art URL.</summary>
    public bool TryGet(TrackIdentity track, out string? artUrl) => _entries.TryGetValue(KeyOf(track), out artUrl);

    /// <summary>Stores (or replaces) the lookup result for <paramref name="track"/>.</summary>
    public void Set(TrackIdentity track, string? artUrl) => _entries[KeyOf(track)] = artUrl;

    private static string KeyOf(TrackIdentity track) => $"{track.Artist}|{track.Title}";
}
