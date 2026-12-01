using Reco.Domain.LibraryIntegration;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Process-wide (Singleton) cache of the last Clementine library inventory, keyed by the database path it
/// was read from, so a Settings change of <c>CLEMENTINE_DB_PATH</c> invalidates it. Loads are serialized by a
/// <see cref="SemaphoreSlim"/> with a double check, so concurrent first loads read the library once.
/// </summary>
internal sealed class ClementineInventoryCache
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private Entry? _entry;

    /// <summary>
    /// Returns the inventory cached for <paramref name="path"/>, or loads it with <paramref name="loader"/>
    /// (replacing any inventory of another path). A failed load caches nothing.
    /// </summary>
    public async Task<IReadOnlyList<LocalTrackRecord>> GetOrLoadAsync(
        string path,
        Func<string, CancellationToken, Task<IReadOnlyList<LocalTrackRecord>>> loader,
        CancellationToken cancellationToken)
    {
        if (TryGetCached(path) is { } cached)
        {
            return cached;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (TryGetCached(path) is { } loadedMeanwhile)
            {
                return loadedMeanwhile;
            }

            var tracks = await loader(path, cancellationToken);
            Volatile.Write(ref _entry, new Entry(path, tracks));
            return tracks;
        }
        finally
        {
            _lock.Release();
        }
    }

    private IReadOnlyList<LocalTrackRecord>? TryGetCached(string path)
    {
        var entry = Volatile.Read(ref _entry);
        return entry is not null && string.Equals(entry.Path, path, StringComparison.Ordinal) ? entry.Tracks : null;
    }

    private sealed class Entry(string path, IReadOnlyList<LocalTrackRecord> tracks)
    {
        public string Path { get; } = path;

        public IReadOnlyList<LocalTrackRecord> Tracks { get; } = tracks;
    }
}
