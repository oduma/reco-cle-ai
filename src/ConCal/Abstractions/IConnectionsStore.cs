using ConCal.Domain;

namespace ConCal.Abstractions;

/// <summary>
/// Persistence port for the music-connections database: processing status, LLM caches,
/// song-artist connections, and Pass 2 renames. Frozen contract (CN-1); every member is a plain
/// <see cref="Task"/> with a defaulted <see cref="CancellationToken"/> (CN-6).
/// </summary>
public interface IConnectionsStore
{
    /// <summary>Creates the schema if missing. Safe to call repeatedly.</summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>Registers library filenames for processing and reports the resulting status counts.</summary>
    Task<SyncStatusResult> SyncProcessingStatusAsync(IReadOnlyCollection<string> filenames, CancellationToken cancellationToken = default);

    /// <summary>Returns the filenames not yet committed by <see cref="CommitTrackBatchAsync"/>.</summary>
    Task<IReadOnlySet<string>> GetPendingFilenamesAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns cached credit decompositions keyed by credit cache key; missing keys are absent.</summary>
    Task<IReadOnlyDictionary<string, CreditDecomposition>> GetCachedCreditsAsync(IReadOnlyCollection<string> creditKeys, CancellationToken cancellationToken = default);

    /// <summary>Inserts or replaces cached credit decompositions.</summary>
    Task UpsertCreditDecompositionsAsync(IReadOnlyCollection<CreditDecomposition> decompositions, CancellationToken cancellationToken = default);

    /// <summary>Returns cached album curator results keyed by album cache key; missing keys are absent.</summary>
    Task<IReadOnlyDictionary<string, AlbumCuratorResult>> GetCachedAlbumsAsync(IReadOnlyCollection<string> albumKeys, CancellationToken cancellationToken = default);

    /// <summary>Inserts or replaces cached album curator results.</summary>
    Task UpsertAlbumCuratorsAsync(IReadOnlyCollection<AlbumCuratorResult> results, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the connections for a batch of tracks and marks those filenames processed. This is the single
    /// atomic transaction boundary for Stage 1C idempotency (CN-5): either everything commits or nothing does.
    /// </summary>
    Task CommitTrackBatchAsync(IReadOnlyCollection<string> batchFilenames, IReadOnlyCollection<SongArtistConnection> connections, CancellationToken cancellationToken = default);

    /// <summary>Returns each distinct stored artist name with its connection count (Pass 2 input).</summary>
    Task<IReadOnlyDictionary<string, int>> GetArtistNameFrequenciesAsync(CancellationToken cancellationToken = default);

    /// <summary>Applies an old-name to new-name artist rename map and returns the number of updated connection rows (CN-5).</summary>
    Task<int> ApplyArtistRenamesAsync(IReadOnlyDictionary<string, string> renameMap, CancellationToken cancellationToken = default);

    /// <summary>Returns aggregate counts for the final run report.</summary>
    Task<ConnectionStoreSummary> GetSummaryAsync(CancellationToken cancellationToken = default);
}
