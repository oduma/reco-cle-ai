using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStoreArtistRenameTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private async Task<ConnectionsStore> CreateSeededStoreAsync()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedConnectionsAsync(
            ("1.mp3", 1, "Daft Punk"), ("2.mp3", 1, "Daft Punk"),
            ("3.mp3", 1, "daft punk"), ("4.mp3", 1, "daft punk"), ("4.mp3", 2, "DAFT PUNK"),
            ("5.mp3", 1, "a"), ("6.mp3", 1, "b"));
        return store;
    }

    [Fact]
    public async Task ApplyArtistRenamesAsync_MergeVariants_ReturnsAffectedRowTotalAndConsolidates()
    {
        var store = await CreateSeededStoreAsync();

        var updated = await store.ApplyArtistRenamesAsync(
            new Dictionary<string, string> { ["daft punk"] = "Daft Punk", ["DAFT PUNK"] = "Daft Punk" });

        updated.Should().Be(3);
        (await store.GetArtistNameFrequenciesAsync()).Should().BeEquivalentTo(
            new Dictionary<string, int> { ["Daft Punk"] = 5, ["a"] = 1, ["b"] = 1 });
        (await ReadArtistAsync("1.mp3", 1)).Should().Be("Daft Punk");
        (await ReadArtistAsync("4.mp3", 2)).Should().Be("Daft Punk");
    }

    [Fact]
    public async Task ApplyArtistRenamesAsync_UnmatchedOldName_ContributesZero()
    {
        var store = await CreateSeededStoreAsync();

        var updated = await store.ApplyArtistRenamesAsync(
            new Dictionary<string, string> { ["Nobody"] = "Somebody", ["a"] = "A" });

        updated.Should().Be(1);
        (await store.GetArtistNameFrequenciesAsync()).Should().NotContainKey("Somebody").And.ContainKey("A");
    }

    [Fact]
    public async Task ApplyArtistRenamesAsync_NoOpEntry_IsSkipped()
    {
        var store = await CreateSeededStoreAsync();

        var updated = await store.ApplyArtistRenamesAsync(
            new Dictionary<string, string> { ["Daft Punk"] = "Daft Punk", ["b"] = "B" });

        updated.Should().Be(1);
        (await store.GetArtistNameFrequenciesAsync())["Daft Punk"].Should().Be(2);
    }

    [Fact]
    public async Task ApplyArtistRenamesAsync_EmptyMap_ReturnsZeroWithoutCreatingAContext()
    {
        var factory = Substitute.For<IDbContextFactory<ConCalDbContext>>();
        var store = new ConnectionsStore(factory, ConnectionsStoreTestFactory.OptionsFor(_database.FilePath));

        var updated = await store.ApplyArtistRenamesAsync(new Dictionary<string, string>());

        updated.Should().Be(0);
        factory.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task ApplyArtistRenamesAsync_AllEntriesNoOp_ReturnsZeroWithoutCreatingAContext()
    {
        var factory = Substitute.For<IDbContextFactory<ConCalDbContext>>();
        var store = new ConnectionsStore(factory, ConnectionsStoreTestFactory.OptionsFor(_database.FilePath));

        var updated = await store.ApplyArtistRenamesAsync(new Dictionary<string, string> { ["x"] = "x", ["Y"] = "Y" });

        updated.Should().Be(0);
        factory.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task ApplyArtistRenamesAsync_NullMap_ThrowsArgumentNullException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.ApplyArtistRenamesAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("renameMap");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ApplyArtistRenamesAsync_NullOrWhitespaceValue_ThrowsBeforeAnyWrite(string? newName)
    {
        var store = await CreateSeededStoreAsync();
        var before = await store.GetArtistNameFrequenciesAsync();

        var act = () => store.ApplyArtistRenamesAsync(
            new Dictionary<string, string> { ["a"] = "A", ["b"] = newName! });

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("renameMap");
        (await store.GetArtistNameFrequenciesAsync()).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task ApplyArtistRenamesAsync_FailureMidway_RollsBackEveryRename()
    {
        var store = await CreateSeededStoreAsync();
        await _database.ExecuteNonQueryAsync(
            "CREATE TRIGGER boom BEFORE UPDATE ON song_artist_connections WHEN NEW.artist_name = 'Boom' " +
            "BEGIN SELECT RAISE(ABORT, 'boom'); END;");

        var act = () => store.ApplyArtistRenamesAsync(new Dictionary<string, string> { ["a"] = "A", ["b"] = "Boom" });

        (await act.Should().ThrowAsync<Exception>()).Which.Message.Should().Contain("boom");
        var frequencies = await store.GetArtistNameFrequenciesAsync();
        frequencies.Should().ContainKey("a").And.ContainKey("b").And.NotContainKey("A");

        await _database.ExecuteNonQueryAsync("DROP TRIGGER boom;");
        (await store.ApplyArtistRenamesAsync(new Dictionary<string, string> { ["a"] = "A" })).Should().Be(1);
    }

    [Fact]
    public async Task ApplyArtistRenamesAsync_CancelledToken_ThrowsAndRenamesNothing()
    {
        var store = await CreateSeededStoreAsync();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => store.ApplyArtistRenamesAsync(new Dictionary<string, string> { ["a"] = "A" }, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        (await store.GetArtistNameFrequenciesAsync()).Should().ContainKey("a");
    }

    private async Task<object?> ReadArtistAsync(string filePath, int rank)
    {
        await using var context = _database.CreateContext();
        return await context.SongArtistConnections
            .Where(c => c.FilePath == filePath && c.ArtistRankOrder == rank)
            .Select(c => c.ArtistName)
            .SingleAsync();
    }
}
