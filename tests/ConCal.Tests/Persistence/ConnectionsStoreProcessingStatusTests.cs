using ConCal.Abstractions;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStoreProcessingStatusTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task SyncProcessingStatusAsync_NullCollection_ThrowsArgumentNullException()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var act = () => store.SyncProcessingStatusAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("filenames");
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_NullElement_ThrowsArgumentExceptionAndWritesNothing()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var act = () => store.SyncProcessingStatusAsync(["a.mp3", null!]);

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("filenames");
        (await ReadStatusAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_NewFilenames_AreInsertedAsPending()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var result = await store.SyncProcessingStatusAsync(["a.mp3", "b.mp3"]);

        result.Should().Be(new SyncStatusResult(TotalSongs: 2, NewlyAdded: 2, AlreadyProcessed: 0, PendingCount: 2));
        (await ReadStatusAsync()).Should().BeEquivalentTo(
            new Dictionary<string, int> { ["a.mp3"] = 0, ["b.mp3"] = 0 });
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_ExistingProcessedRow_StaysProcessed()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedProcessingStatusAsync(("done.mp3", 1), ("old.mp3", 0));

        var result = await store.SyncProcessingStatusAsync(["done.mp3", "new.mp3"]);

        result.Should().Be(new SyncStatusResult(TotalSongs: 3, NewlyAdded: 1, AlreadyProcessed: 1, PendingCount: 2));
        (await ReadStatusAsync()).Should().BeEquivalentTo(
            new Dictionary<string, int> { ["done.mp3"] = 1, ["old.mp3"] = 0, ["new.mp3"] = 0 });
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_DuplicateInput_YieldsOneRow()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var result = await store.SyncProcessingStatusAsync(["a", "a"]);

        result.Should().Be(new SyncStatusResult(1, 1, 0, 1));
        (await ReadStatusAsync()).Keys.Should().Equal("a");
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_CaseVariants_AreDistinctRows()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var result = await store.SyncProcessingStatusAsync(["A", "a"]);

        result.Should().Be(new SyncStatusResult(2, 2, 0, 2));
        (await ReadStatusAsync()).Keys.Should().BeEquivalentTo("A", "a");
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_EmptyInput_AddsNothingAndReportsAccurateCounts()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedProcessingStatusAsync(("p.mp3", 1), ("q.mp3", 0), ("r.mp3", 0));

        var result = await store.SyncProcessingStatusAsync([]);

        result.Should().Be(new SyncStatusResult(TotalSongs: 3, NewlyAdded: 0, AlreadyProcessed: 1, PendingCount: 2));
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_ReRun_AddsNothing()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        string[] filenames = ["a.mp3", "b.mp3", "c.mp3"];
        await store.SyncProcessingStatusAsync(filenames);

        var result = await store.SyncProcessingStatusAsync(filenames);

        result.Should().Be(new SyncStatusResult(3, 0, 0, 3));
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_1500Filenames_SpanningChunks_Succeeds()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedProcessingStatusAsync(("song-0001.mp3", 1), ("song-0750.mp3", 1), ("song-1499.mp3", 0));
        var filenames = Enumerable.Range(0, 1500).Select(i => $"song-{i:D4}.mp3").ToArray();

        var result = await store.SyncProcessingStatusAsync(filenames);

        result.Should().Be(new SyncStatusResult(TotalSongs: 1500, NewlyAdded: 1497, AlreadyProcessed: 2, PendingCount: 1498));
        (result.AlreadyProcessed + result.PendingCount).Should().Be(result.TotalSongs);
        (await ReadStatusAsync()).Should().HaveCount(1500);
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_CancelledToken_ThrowsOperationCanceledException()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => store.SyncProcessingStatusAsync(["a.mp3"], cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        (await ReadStatusAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_ConcurrentCalls_AreSerialisedWithoutLosingRows()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        var batches = Enumerable.Range(0, 8)
            .Select(b => Enumerable.Range(0, 50).Select(i => $"b{b}-{i}.mp3").Append("shared.mp3").ToArray())
            .ToArray();

        var results = await Task.WhenAll(batches.Select(b => store.SyncProcessingStatusAsync(b)));

        results.Sum(r => r.NewlyAdded).Should().Be(401);
        (await ReadStatusAsync()).Should().HaveCount(401);
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_WriteFails_RollsBackAndReleasesTheWriteLock()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await ExecuteSqlAsync(
            "CREATE TRIGGER reject_poison BEFORE INSERT ON processing_status WHEN NEW.filename = 'poison' " +
            "BEGIN SELECT RAISE(ABORT, 'poison rejected'); END;");

        var act = () => store.SyncProcessingStatusAsync(["a.mp3", "poison"]);

        await act.Should().ThrowAsync<DbUpdateException>();
        (await ReadStatusAsync()).Should().BeEmpty();

        await ExecuteSqlAsync("DROP TRIGGER reject_poison;");
        var retry = store.SyncProcessingStatusAsync(["a.mp3"]);
        (await Task.WhenAny(retry, Task.Delay(TimeSpan.FromSeconds(10)))).Should().BeSameAs(retry);
        (await retry).Should().Be(new SyncStatusResult(1, 1, 0, 1));
    }

    [Fact]
    public async Task GetPendingFilenamesAsync_EmptyTable_ReturnsEmptySet()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var pending = await store.GetPendingFilenamesAsync();

        pending.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPendingFilenamesAsync_AllProcessed_ReturnsEmptySet()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedProcessingStatusAsync(("a.mp3", 1), ("b.mp3", 1));

        var pending = await store.GetPendingFilenamesAsync();

        pending.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPendingFilenamesAsync_Mixed_ReturnsOnlyUnprocessed()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedProcessingStatusAsync(("a.mp3", 1), ("b.mp3", 0), ("c.mp3", 0));

        var pending = await store.GetPendingFilenamesAsync();

        pending.Should().BeEquivalentTo("b.mp3", "c.mp3");
    }

    [Fact]
    public async Task GetPendingFilenamesAsync_UsesOrdinalComparison()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedProcessingStatusAsync(("a", 0));

        var pending = await store.GetPendingFilenamesAsync();

        pending.Contains("a").Should().BeTrue();
        pending.Contains("A").Should().BeFalse();
    }

    private async Task ExecuteSqlAsync(string sql)
    {
        await using var connection = _database.OpenConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private async Task<Dictionary<string, int>> ReadStatusAsync()
    {
        await using var context = _database.CreateContext();
        return await context.ProcessingStatus.ToDictionaryAsync(p => p.Filename, p => p.Processed, StringComparer.Ordinal);
    }
}
