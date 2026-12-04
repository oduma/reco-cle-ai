using System.Diagnostics;
using ConCal.Abstractions;
using ConCal.Domain;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ConCal.Tests.Persistence;

/// <summary>
/// AC-11: one DI-resolved store shared by parallel pipeline workers. Writers are serialised by the store's lock while
/// readers run concurrently under WAL; nothing throws and the final counts equal the sums of every input.
/// </summary>
[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStoreConcurrencyTests
{
    private const int Iterations = 3;
    private const int Committers = 4;
    private const int BatchesPerCommitter = 5;
    private const int FilesPerBatch = 5;
    private const int ConnectionsPerFile = 2;
    private const int CreditWriters = 2;
    private const int AlbumWriters = 2;
    private const int KeysPerCacheWriter = 60;
    private const int KeysPerCacheBatch = 20;
    private const int Readers = 3;
    private const int ReadsPerReader = 10;

    [Fact]
    public async Task ParallelMixedWritersAndReaders_OnOneStore_LoseNothingAndThrowNothing()
    {
        var stopwatch = Stopwatch.StartNew();
        for (var iteration = 0; iteration < Iterations; iteration++)
        {
            await RunIterationAsync();
        }

        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(15), "the suite budget is ~5 s on a typical machine");
    }

    private static async Task RunIterationAsync()
    {
        using var database = new TempSqliteDatabase();
        await using var provider = PersistenceServiceProviderFactory.Build(database);
        var store = provider.GetRequiredService<IConnectionsStore>();
        await store.InitializeAsync();

        var batches = Enumerable.Range(0, Committers * BatchesPerCommitter)
            .Select(b => Enumerable.Range(0, FilesPerBatch).Select(f => $"/music/b{b:D2}/f{f}.mp3").ToArray())
            .ToArray();
        await store.SyncProcessingStatusAsync(batches.SelectMany(b => b).ToArray());

        List<Task> workers = [];
        for (var c = 0; c < Committers; c++)
        {
            var committer = c;
            workers.Add(Task.Run(async () =>
            {
                for (var i = 0; i < BatchesPerCommitter; i++)
                {
                    var batch = batches[(committer * BatchesPerCommitter) + i];
                    var connections = batch
                        .SelectMany(file => Enumerable.Range(1, ConnectionsPerFile).Select(rank =>
                            new SongArtistConnection("T", file, "/music", "Album", false, $"Artist {rank}", rank, ArtistType.MainArtist)))
                        .ToArray();
                    await store.CommitTrackBatchAsync(batch, connections);
                }
            }));
        }

        for (var w = 0; w < CreditWriters; w++)
        {
            var writer = w;
            workers.Add(Task.Run(async () =>
            {
                foreach (var chunk in Enumerable.Range(0, KeysPerCacheWriter).Chunk(KeysPerCacheBatch))
                {
                    await store.UpsertCreditDecompositionsAsync(chunk
                        .Select(k => new CreditDecomposition($"credit-{writer}-{k}", "Raw", ["A"], ["F"]))
                        .ToArray());
                }
            }));
        }

        for (var w = 0; w < AlbumWriters; w++)
        {
            var writer = w;
            workers.Add(Task.Run(async () =>
            {
                foreach (var chunk in Enumerable.Range(0, KeysPerCacheWriter).Chunk(KeysPerCacheBatch))
                {
                    await store.UpsertAlbumCuratorsAsync(chunk
                        .Select(k => new AlbumCuratorResult($"album-{writer}-{k}", "Raw", ["Curator"]))
                        .ToArray());
                }
            }));
        }

        var creditKeys = Enumerable.Range(0, KeysPerCacheWriter).Select(k => $"credit-0-{k}").ToArray();
        for (var r = 0; r < Readers; r++)
        {
            workers.Add(Task.Run(async () =>
            {
                for (var i = 0; i < ReadsPerReader; i++)
                {
                    (await store.GetCachedCreditsAsync(creditKeys)).Count.Should().BeInRange(0, KeysPerCacheWriter);
                    var summary = await store.GetSummaryAsync();
                    (summary.ProcessedSongs + summary.PendingSongs).Should().Be(summary.TotalSongs);
                    await store.GetPendingFilenamesAsync();
                }
            }));
        }

        workers.Should().HaveCountGreaterThanOrEqualTo(8);
        await Task.WhenAll(workers);

        const int totalFiles = Committers * BatchesPerCommitter * FilesPerBatch;
        (await store.GetSummaryAsync()).Should().Be(new ConnectionStoreSummary(
            TotalSongs: totalFiles,
            ProcessedSongs: totalFiles,
            PendingSongs: 0,
            TotalConnections: totalFiles * ConnectionsPerFile,
            DistinctArtists: ConnectionsPerFile));

        await using var context = database.CreateContext();
        (await context.CreditDecompositionCache.CountAsync()).Should().Be(CreditWriters * KeysPerCacheWriter);
        (await context.AlbumCuratorCache.CountAsync()).Should().Be(AlbumWriters * KeysPerCacheWriter);
    }
}
