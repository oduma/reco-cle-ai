using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Persistence.Entities;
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
        ArgumentNullException.ThrowIfNull(filenames);
        var distinct = new HashSet<string>(StringComparer.Ordinal);
        foreach (var filename in filenames)
        {
            if (filename is null)
            {
                throw new ArgumentException("Filenames must not contain null elements.", nameof(filenames));
            }

            distinct.Add(filename);
        }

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

    public Task<IReadOnlyDictionary<string, CreditDecomposition>> GetCachedCreditsAsync(
        IReadOnlyCollection<string> creditKeys, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task UpsertCreditDecompositionsAsync(
        IReadOnlyCollection<CreditDecomposition> decompositions, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task<IReadOnlyDictionary<string, AlbumCuratorResult>> GetCachedAlbumsAsync(
        IReadOnlyCollection<string> albumKeys, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task UpsertAlbumCuratorsAsync(
        IReadOnlyCollection<AlbumCuratorResult> results, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task CommitTrackBatchAsync(
        IReadOnlyCollection<string> batchFilenames,
        IReadOnlyCollection<SongArtistConnection> connections,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task<IReadOnlyDictionary<string, int>> GetArtistNameFrequenciesAsync(
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task<int> ApplyArtistRenamesAsync(
        IReadOnlyDictionary<string, string> renameMap, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public async Task<ConnectionStoreSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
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
