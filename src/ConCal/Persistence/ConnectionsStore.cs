using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Persistence.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ConCal.Persistence;

/// <summary>
/// EF Core implementation of <see cref="IConnectionsStore"/> over <c>music_connections.db</c>. Every operation uses a
/// fresh <see cref="ConCalDbContext"/>. Writes are serialised in-process by a single-slot semaphore and each runs in
/// exactly one transaction; reads take no lock (WAL permits concurrent readers). Key-set queries are chunked through
/// <see cref="KeyChunker"/> and parameterised by EF Core.
/// </summary>
internal sealed class ConnectionsStore : IConnectionsStore
{
    private const string EnableWalSql = "PRAGMA journal_mode=WAL;";

    private const int Pending = 0;

    private const int Processed = 1;

    private readonly IDbContextFactory<ConCalDbContext> _contextFactory;

    private readonly string _outputDbPath;

    // Never exposes AvailableWaitHandle, so it holds no unmanaged resource and needs no disposal.
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public ConnectionsStore(IDbContextFactory<ConCalDbContext> contextFactory, IOptions<ConCalOptions> options)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        ArgumentNullException.ThrowIfNull(options);
        _contextFactory = contextFactory;
        _outputDbPath = options.Value.Database.OutputDbPath.Trim();
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_outputDbPath.Length == 0)
        {
            throw new InvalidOperationException("The output database path is not configured.");
        }

        EnsureDatabaseDirectory(_outputDbPath);

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(EnableWalSql, cancellationToken);
    }

    public async Task<SyncStatusResult> SyncProcessingStatusAsync(
        IReadOnlyCollection<string> filenames, CancellationToken cancellationToken = default)
    {
        var distinct = DistinctKeys(filenames, nameof(filenames));

        return await WriteAsync(
            async (db, ct) =>
            {
                var inserted = 0;
                foreach (var chunk in KeyChunker.Chunk(distinct))
                {
                    var existing = await db.ProcessingStatus
                        .Where(p => chunk.Contains(p.Filename))
                        .Select(p => p.Filename)
                        .ToListAsync(ct);
                    var existingSet = new HashSet<string>(existing, StringComparer.Ordinal);

                    foreach (var filename in chunk)
                    {
                        if (!existingSet.Contains(filename))
                        {
                            db.ProcessingStatus.Add(new ProcessingStatusEntity { Filename = filename, Processed = Pending });
                            inserted++;
                        }
                    }
                }

                await db.SaveChangesAsync(ct);

                var total = await db.ProcessingStatus.CountAsync(ct);
                var processed = await db.ProcessingStatus.CountAsync(p => p.Processed == Processed, ct);
                var pending = await db.ProcessingStatus.CountAsync(p => p.Processed == Pending, ct);
                return new SyncStatusResult(total, inserted, processed, pending);
            },
            cancellationToken);
    }

    public async Task<IReadOnlySet<string>> GetPendingFilenamesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var pending = await db.ProcessingStatus
            .Where(p => p.Processed == Pending)
            .Select(p => p.Filename)
            .ToListAsync(cancellationToken);
        return new HashSet<string>(pending, StringComparer.Ordinal);
    }

    public async Task<IReadOnlyDictionary<string, CreditDecomposition>> GetCachedCreditsAsync(
        IReadOnlyCollection<string> creditKeys, CancellationToken cancellationToken = default)
    {
        var keys = DistinctKeys(creditKeys, nameof(creditKeys));
        var cached = new Dictionary<string, CreditDecomposition>(StringComparer.Ordinal);
        if (keys.Count == 0)
        {
            return cached;
        }

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        foreach (var chunk in KeyChunker.Chunk(keys))
        {
            var rows = await db.CreditDecompositionCache
                .AsNoTracking()
                .Where(e => chunk.Contains(e.CreditKey))
                .ToListAsync(cancellationToken);

            foreach (var row in rows)
            {
                cached[row.CreditKey] = new CreditDecomposition(
                    row.CreditKey,
                    row.RawCredit,
                    JsonStringList.Deserialize(row.PrimaryArtistsJson),
                    JsonStringList.Deserialize(row.FeaturedArtistsJson));
            }
        }

        return cached;
    }

    public async Task UpsertCreditDecompositionsAsync(
        IReadOnlyCollection<CreditDecomposition> decompositions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(decompositions);
        var byKey = new Dictionary<string, CreditDecomposition>(StringComparer.Ordinal);
        foreach (var decomposition in decompositions)
        {
            if (decomposition?.CreditKey is null
                || decomposition.RawCredit is null
                || !IsCompleteList(decomposition.PrimaryArtists)
                || !IsCompleteList(decomposition.FeaturedArtists))
            {
                throw new ArgumentException(
                    "Credit decompositions must have a key, raw credit, and artist lists without null values.",
                    nameof(decompositions));
            }

            byKey[decomposition.CreditKey] = decomposition;
        }

        if (byKey.Count == 0)
        {
            return;
        }

        await WriteAsync(
            async (db, ct) =>
            {
                foreach (var chunk in KeyChunker.Chunk(byKey.Keys))
                {
                    var existing = await db.CreditDecompositionCache
                        .Where(e => chunk.Contains(e.CreditKey))
                        .ToDictionaryAsync(e => e.CreditKey, StringComparer.Ordinal, ct);

                    foreach (var key in chunk)
                    {
                        if (!existing.TryGetValue(key, out var entity))
                        {
                            entity = new CreditDecompositionCacheEntity { CreditKey = key };
                            db.CreditDecompositionCache.Add(entity);
                        }

                        var decomposition = byKey[key];
                        entity.RawCredit = decomposition.RawCredit;
                        entity.PrimaryArtistsJson = JsonStringList.Serialize(decomposition.PrimaryArtists);
                        entity.FeaturedArtistsJson = JsonStringList.Serialize(decomposition.FeaturedArtists);
                    }
                }

                await db.SaveChangesAsync(ct);
            },
            cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, AlbumCuratorResult>> GetCachedAlbumsAsync(
        IReadOnlyCollection<string> albumKeys, CancellationToken cancellationToken = default)
    {
        var keys = DistinctKeys(albumKeys, nameof(albumKeys));
        var cached = new Dictionary<string, AlbumCuratorResult>(StringComparer.Ordinal);
        if (keys.Count == 0)
        {
            return cached;
        }

        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        foreach (var chunk in KeyChunker.Chunk(keys))
        {
            var rows = await db.AlbumCuratorCache
                .AsNoTracking()
                .Where(e => chunk.Contains(e.AlbumKey))
                .ToListAsync(cancellationToken);

            foreach (var row in rows)
            {
                cached[row.AlbumKey] = new AlbumCuratorResult(
                    row.AlbumKey, row.RawAlbum, JsonStringList.Deserialize(row.CuratorsJson));
            }
        }

        return cached;
    }

    public async Task UpsertAlbumCuratorsAsync(
        IReadOnlyCollection<AlbumCuratorResult> results, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(results);
        var byKey = new Dictionary<string, AlbumCuratorResult>(StringComparer.Ordinal);
        foreach (var result in results)
        {
            if (result?.AlbumKey is null || result.RawAlbum is null || !IsCompleteList(result.Curators))
            {
                throw new ArgumentException(
                    "Album curator results must have a key, raw album, and a curator list without null values.",
                    nameof(results));
            }

            byKey[result.AlbumKey] = result;
        }

        if (byKey.Count == 0)
        {
            return;
        }

        await WriteAsync(
            async (db, ct) =>
            {
                foreach (var chunk in KeyChunker.Chunk(byKey.Keys))
                {
                    var existing = await db.AlbumCuratorCache
                        .Where(e => chunk.Contains(e.AlbumKey))
                        .ToDictionaryAsync(e => e.AlbumKey, StringComparer.Ordinal, ct);

                    foreach (var key in chunk)
                    {
                        if (!existing.TryGetValue(key, out var entity))
                        {
                            entity = new AlbumCuratorCacheEntity { AlbumKey = key };
                            db.AlbumCuratorCache.Add(entity);
                        }

                        var result = byKey[key];
                        entity.RawAlbum = result.RawAlbum;
                        entity.CuratorsJson = JsonStringList.Serialize(result.Curators);
                    }
                }

                await db.SaveChangesAsync(ct);
            },
            cancellationToken);
    }

    public async Task CommitTrackBatchAsync(
        IReadOnlyCollection<string> batchFilenames,
        IReadOnlyCollection<SongArtistConnection> connections,
        CancellationToken cancellationToken = default)
    {
        var batchSet = DistinctKeys(batchFilenames, nameof(batchFilenames));
        ArgumentNullException.ThrowIfNull(connections);

        // Validate and map every connection before any database access, so invalid input never starts a write.
        List<SongArtistConnectionEntity> entities = new(connections.Count);
        foreach (var connection in connections)
        {
            if (connection is null || !batchSet.Contains(connection.FilePath))
            {
                throw new ArgumentException(
                    "Connections must be non-null and belong to a file in the batch.", nameof(connections));
            }

            entities.Add(ToEntity(connection));
        }

        if (batchSet.Count == 0)
        {
            return;
        }

        await WriteAsync(
            async (db, ct) =>
            {
                foreach (var chunk in KeyChunker.Chunk(batchSet))
                {
                    await db.SongArtistConnections.Where(c => chunk.Contains(c.FilePath)).ExecuteDeleteAsync(ct);
                }

                db.SongArtistConnections.AddRange(entities);
                await db.SaveChangesAsync(ct);

                // Filenames absent from processing_status are not registered here (sync owns that); they update 0 rows.
                foreach (var chunk in KeyChunker.Chunk(batchSet))
                {
                    await db.ProcessingStatus
                        .Where(p => chunk.Contains(p.Filename))
                        .ExecuteUpdateAsync(s => s.SetProperty(p => p.Processed, Processed), ct);
                }
            },
            cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, int>> GetArtistNameFrequenciesAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var groups = await db.SongArtistConnections
            .GroupBy(c => c.ArtistName)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var frequencies = new Dictionary<string, int>(groups.Count, StringComparer.Ordinal);
        foreach (var group in groups)
        {
            frequencies.Add(group.Key, group.Count);
        }

        return frequencies;
    }

    public async Task<int> ApplyArtistRenamesAsync(
        IReadOnlyDictionary<string, string> renameMap, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(renameMap);
        List<KeyValuePair<string, string>> renames = [];
        foreach (var entry in renameMap)
        {
            if (string.IsNullOrWhiteSpace(entry.Value))
            {
                throw new ArgumentException("Rename targets must not be null or whitespace.", nameof(renameMap));
            }

            if (!string.Equals(entry.Key, entry.Value, StringComparison.Ordinal))
            {
                renames.Add(entry);
            }
        }

        if (renames.Count == 0)
        {
            return 0;
        }

        // Renames never touch the (file_path, artist_rank_order) key, so merging variants cannot collide.
        return await WriteAsync(
            async (db, ct) =>
            {
                var updated = 0;
                foreach (var (oldName, newName) in renames)
                {
                    updated += await db.SongArtistConnections
                        .Where(c => c.ArtistName == oldName)
                        .ExecuteUpdateAsync(s => s.SetProperty(c => c.ArtistName, newName), ct);
                }

                return updated;
            },
            cancellationToken);
    }

    public async Task<ConnectionStoreSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var snapshot = await BeginReadSnapshotAsync(db, cancellationToken);
        var totalSongs = await db.ProcessingStatus.CountAsync(cancellationToken);
        var processedSongs = await db.ProcessingStatus.CountAsync(p => p.Processed == Processed, cancellationToken);
        var pendingSongs = await db.ProcessingStatus.CountAsync(p => p.Processed == Pending, cancellationToken);
        var totalConnections = await db.SongArtistConnections.CountAsync(cancellationToken);
        var distinctArtists = await db.SongArtistConnections
            .Select(c => c.ArtistName)
            .Distinct()
            .CountAsync(cancellationToken);
        return new ConnectionStoreSummary(totalSongs, processedSongs, pendingSongs, totalConnections, distinctArtists);
    }

    /// <summary>
    /// Creates the directory that will hold <paramref name="path"/> (resolved against the current directory) and
    /// returns it, or returns <see langword="null"/> when the path has no parent directory (a filesystem root).
    /// </summary>
    internal static string? EnsureDatabaseDirectory(string path)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (string.IsNullOrEmpty(directory))
        {
            return null;
        }

        Directory.CreateDirectory(directory);
        return directory;
    }

    /// <summary>
    /// Starts a deferred (<c>BEGIN</c>) transaction so a multi-query read sees one consistent WAL snapshot while
    /// writers keep committing. It takes no write lock and is never committed; disposal simply ends it.
    /// </summary>
    private static async Task<SqliteTransaction> BeginReadSnapshotAsync(ConCalDbContext db, CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        var transaction = ((SqliteConnection)db.Database.GetDbConnection()).BeginTransaction(deferred: true);
        await db.Database.UseTransactionAsync(transaction, cancellationToken);
        return transaction;
    }

    /// <summary>
    /// Validates <paramref name="keys"/> (no null collection or element) and returns its ordinal-distinct set.
    /// </summary>
    private static HashSet<string> DistinctKeys(IReadOnlyCollection<string> keys, string paramName)
    {
        ArgumentNullException.ThrowIfNull(keys, paramName);
        var distinct = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in keys)
        {
            if (key is null)
            {
                throw new ArgumentException("The collection must not contain null elements.", paramName);
            }

            distinct.Add(key);
        }

        return distinct;
    }

    /// <summary>Maps a domain connection to its row; throws for an undefined <see cref="ArtistType"/>.</summary>
    private static SongArtistConnectionEntity ToEntity(SongArtistConnection connection) => new()
    {
        Title = connection.Title,
        FilePath = connection.FilePath,
        DirectoryPath = connection.DirectoryPath,
        Album = connection.Album,
        IsCollection = connection.IsCollection,
        ArtistName = connection.ArtistName,
        ArtistRankOrder = connection.ArtistRankOrder,
        ArtistType = connection.ArtistType.ToDatabaseValue(),
    };

    /// <summary>True when <paramref name="values"/> is non-null and holds no null strings.</summary>
    private static bool IsCompleteList(IReadOnlyList<string>? values) =>
        values is not null && values.All(value => value is not null);

    /// <summary>Runs a result-less <paramref name="work"/> through <see cref="WriteAsync{T}"/>.</summary>
    private Task WriteAsync(Func<ConCalDbContext, CancellationToken, Task> work, CancellationToken cancellationToken) =>
        WriteAsync(
            async (db, ct) =>
            {
                await work(db, ct);
                return true;
            },
            cancellationToken);

    /// <summary>
    /// Runs <paramref name="work"/> under the write lock inside a single transaction. Shared by every write member.
    /// </summary>
    private async Task<T> WriteAsync<T>(
        Func<ConCalDbContext, CancellationToken, Task<T>> work, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            return await RunInTransactionAsync(work, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>
    /// Runs <paramref name="work"/> on a fresh context in one transaction, committing only if it completes;
    /// otherwise disposal rolls the transaction back.
    /// </summary>
    private async Task<T> RunInTransactionAsync<T>(
        Func<ConCalDbContext, CancellationToken, Task<T>> work, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await work(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
