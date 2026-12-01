using System.Collections.Concurrent;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Process-wide (Singleton) album-art lookup results for <see cref="LastFmGateway"/>, keyed
/// case-insensitively. A <see langword="null"/> value means "looked up, no art found".
/// </summary>
internal sealed class LastFmArtCache
{
    private readonly ConcurrentDictionary<string, string?> _entries = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Returns whether <paramref name="key"/> has been looked up, and its (possibly null) art URL.</summary>
    public bool TryGet(string key, out string? artUrl) => _entries.TryGetValue(key, out artUrl);

    /// <summary>Stores (or replaces) the lookup result for <paramref name="key"/>.</summary>
    public void Set(string key, string? artUrl) => _entries[key] = artUrl;
}
