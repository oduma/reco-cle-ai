using ConCal.Domain;
using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStoreCommitBatchTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    /// <summary>Raw persisted row, as read back with SQL (bool <c>is_collection</c> read as its stored integer).</summary>
    private sealed record Row(string Title, string FilePath, string DirectoryPath, string Album, long IsCollection,
        string ArtistName, long RankOrder, string ArtistType);

    private static SongArtistConnection Connection(
        string filePath, int rank, string artist, ArtistType type = ArtistType.MainArtist, bool isCollection = false) =>
        new($"Title of {filePath}", filePath, "/music/dir", "Album", isCollection, artist, rank, type);

    private async Task<ConnectionsStore> CreateStoreWithPendingAsync(params string[] filenames)
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await store.SyncProcessingStatusAsync(filenames);
        return store;
    }

    [Fact]
    public async Task Commit_NewSong_InsertsConnectionsAndMarksProcessed()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3", "b.mp3");

        await store.CommitTrackBatchAsync(["a.mp3"], [Connection("a.mp3", 1, "Miles"), Connection("a.mp3", 2, "Trane")]);

        (await ReadRowsAsync()).Select(r => (r.FilePath, r.RankOrder, r.ArtistName))
            .Should().Equal(("a.mp3", 1L, "Miles"), ("a.mp3", 2L, "Trane"));
        (await ReadStatusAsync()).Should().BeEquivalentTo(new Dictionary<string, int> { ["a.mp3"] = 1, ["b.mp3"] = 0 });
        (await store.GetPendingFilenamesAsync()).Should().BeEquivalentTo("b.mp3");
    }

    [Fact]
    public async Task Commit_PersistsExactValues_ForEveryArtistTypeCollectionFlagAndRank()
    {
        var store = await CreateStoreWithPendingAsync("c.mp3");
        SongArtistConnection[] connections =
        [
            new("T", "c.mp3", "/d/c", "Al", true, "A1", 1, ArtistType.MainArtist),
            new("T", "c.mp3", "/d/c", "Al", true, "A2", 2, ArtistType.FeaturedArtist),
            new("T", "c.mp3", "/d/c", "Al", true, "A3", 3, ArtistType.Curator),
            new("T", "c.mp3", "/d/c", "Al", true, "A4", 4, ArtistType.Composer),
            new("T", "c.mp3", "/d/c", "Al", true, "A5", 5, ArtistType.Remixer),
        ];

        await store.CommitTrackBatchAsync(["c.mp3"], connections);
        await store.SyncProcessingStatusAsync(["n.mp3"]);
        await store.CommitTrackBatchAsync(["n.mp3"], [new("N", "n.mp3", "/d/n", "Single", false, "B", 1, ArtistType.MainArtist)]);

        (await ReadRowsAsync()).Should().Equal(
            new Row("T", "c.mp3", "/d/c", "Al", 1, "A1", 1, "main artist"),
            new Row("T", "c.mp3", "/d/c", "Al", 1, "A2", 2, "featured artist"),
            new Row("T", "c.mp3", "/d/c", "Al", 1, "A3", 3, "curator"),
            new Row("T", "c.mp3", "/d/c", "Al", 1, "A4", 4, "composer"),
            new Row("T", "c.mp3", "/d/c", "Al", 1, "A5", 5, "remixer"),
            new Row("N", "n.mp3", "/d/n", "Single", 0, "B", 1, "main artist"));
    }

    [Fact]
    public async Task Commit_ReplacesExistingConnectionsForBatchSongs_AndLeavesOtherSongsUntouched()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3", "other.mp3");
        await _database.SeedConnectionsAsync(
            ("a.mp3", 1, "Stale One"), ("a.mp3", 2, "Stale Two"), ("a.mp3", 3, "Stale Three"), ("other.mp3", 1, "Keep"));

        await store.CommitTrackBatchAsync(["a.mp3"], [Connection("a.mp3", 1, "Fresh")]);

        (await ReadRowsAsync()).Select(r => (r.FilePath, r.RankOrder, r.ArtistName))
            .Should().Equal(("a.mp3", 1L, "Fresh"), ("other.mp3", 1L, "Keep"));
        (await ReadStatusAsync())["other.mp3"].Should().Be(0);
    }

    [Fact]
    public async Task Commit_UntaggedSongWithNoConnections_DeletesStaleRowsAndMarksProcessed()
    {
        var store = await CreateStoreWithPendingAsync("untagged.mp3");
        await _database.SeedConnectionsAsync(("untagged.mp3", 1, "Stale"));

        await store.CommitTrackBatchAsync(["untagged.mp3"], []);

        (await ReadRowsAsync()).Should().BeEmpty();
        (await ReadStatusAsync())["untagged.mp3"].Should().Be(1);
    }

    [Fact]
    public async Task Commit_DuplicateBatchFilenames_AreDeduplicated()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3");

        await store.CommitTrackBatchAsync(["a.mp3", "a.mp3"], [Connection("a.mp3", 1, "Miles")]);

        (await ReadRowsAsync()).Should().ContainSingle();
        (await ReadStatusAsync()).Should().BeEquivalentTo(new Dictionary<string, int> { ["a.mp3"] = 1 });
    }

    [Fact]
    public async Task Commit_SameBatchTwice_IsIdempotent()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3", "b.mp3");
        string[] batch = ["a.mp3", "b.mp3"];
        SongArtistConnection[] connections =
            [Connection("a.mp3", 1, "X"), Connection("a.mp3", 2, "Y", ArtistType.FeaturedArtist), Connection("b.mp3", 1, "Z")];

        await store.CommitTrackBatchAsync(batch, connections);
        var first = await ReadRowsAsync();
        await store.CommitTrackBatchAsync(batch, connections);

        (await ReadRowsAsync()).Should().Equal(first);
        first.Should().HaveCount(3);
        (await ReadStatusAsync()).Values.Should().AllBeEquivalentTo(1);
    }

    [Fact]
    public async Task Commit_BatchFilenameNotRegistered_IsNotInsertedIntoProcessingStatus()
    {
        var store = await CreateStoreWithPendingAsync("known.mp3");

        await store.CommitTrackBatchAsync(["known.mp3", "unregistered.mp3"], [Connection("unregistered.mp3", 1, "A")]);

        (await ReadStatusAsync()).Should().BeEquivalentTo(new Dictionary<string, int> { ["known.mp3"] = 1 });
        (await ReadRowsAsync()).Should().ContainSingle().Which.FilePath.Should().Be("unregistered.mp3");
    }

    [Fact]
    public async Task Commit_DuplicatePrimaryKeyInBatch_RollsBackEverything()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3", "b.mp3");
        await _database.SeedConnectionsAsync(("a.mp3", 1, "Original"));
        var before = await ReadRowsAsync();

        var act = () => store.CommitTrackBatchAsync(
            ["a.mp3", "b.mp3"],
            [Connection("a.mp3", 1, "New"), Connection("b.mp3", 1, "Dup 1"), Connection("b.mp3", 1, "Dup 2")]);

        // EF's change tracker rejects the duplicate key in AddRange, after the delete has run inside the transaction.
        await act.Should().ThrowExactlyAsync<InvalidOperationException>();
        (await ReadRowsAsync()).Should().Equal(before);
        (await ReadStatusAsync()).Values.Should().AllBeEquivalentTo(0);
    }

    [Fact]
    public async Task Commit_DatabaseRejectsInsert_ThrowsDbUpdateExceptionAndRollsBackEverything()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3", "b.mp3");
        await _database.SeedConnectionsAsync(("a.mp3", 1, "Original"), ("b.mp3", 1, "Original B"));
        var before = await ReadRowsAsync();
        var notNullViolation = Connection("b.mp3", 1, "B") with { Title = null! };

        var act = () => store.CommitTrackBatchAsync(["a.mp3", "b.mp3"], [Connection("a.mp3", 1, "New"), notNullViolation]);

        await act.Should().ThrowExactlyAsync<DbUpdateException>();
        (await ReadRowsAsync()).Should().Equal(before);
        (await ReadStatusAsync()).Values.Should().AllBeEquivalentTo(0);
    }

    [Fact]
    public async Task Commit_StatusUpdateFails_RollsBackDeletesAndInserts_AndReleasesTheLock()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3");
        await _database.SeedConnectionsAsync(("a.mp3", 1, "Original"), ("a.mp3", 2, "Original Two"));
        var before = await ReadRowsAsync();
        await _database.ExecuteNonQueryAsync(
            "CREATE TRIGGER boom BEFORE UPDATE ON processing_status BEGIN SELECT RAISE(ABORT, 'boom'); END;");

        var act = () => store.CommitTrackBatchAsync(["a.mp3"], [Connection("a.mp3", 1, "Replacement")]);

        (await act.Should().ThrowAsync<Exception>()).Which.Message.Should().Contain("boom");
        (await ReadRowsAsync()).Should().Equal(before);
        (await ReadStatusAsync())["a.mp3"].Should().Be(0);

        await _database.ExecuteNonQueryAsync("DROP TRIGGER boom;");
        await store.CommitTrackBatchAsync(["a.mp3"], [Connection("a.mp3", 1, "Replacement")]);
        (await ReadRowsAsync()).Should().ContainSingle().Which.ArtistName.Should().Be("Replacement");
    }

    [Fact]
    public async Task Commit_ConnectionOutsideBatch_ThrowsArgumentExceptionAndLeavesDatabaseUnchanged()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3");
        await _database.SeedConnectionsAsync(("a.mp3", 1, "Original"));

        var act = () => store.CommitTrackBatchAsync(["a.mp3"], [Connection("a.mp3", 1, "New"), Connection("x.mp3", 1, "X")]);

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("connections");
        (await ReadRowsAsync()).Should().ContainSingle().Which.ArtistName.Should().Be("Original");
        (await ReadStatusAsync())["a.mp3"].Should().Be(0);
    }

    [Fact]
    public async Task Commit_ConnectionFilePathDiffersOnlyByCase_IsOutsideTheBatch()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3");

        var act = () => store.CommitTrackBatchAsync(["a.mp3"], [Connection("A.mp3", 1, "X")]);

        await act.Should().ThrowAsync<ArgumentException>();
        (await ReadRowsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Commit_UndefinedArtistType_ThrowsBeforeAnyWrite()
    {
        var store = await CreateStoreWithPendingAsync("a.mp3");
        await _database.SeedConnectionsAsync(("a.mp3", 1, "Original"));

        var act = () => store.CommitTrackBatchAsync(
            ["a.mp3"], [Connection("a.mp3", 1, "Ok"), Connection("a.mp3", 2, "Bad", (ArtistType)99)]);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
        (await ReadRowsAsync()).Should().ContainSingle().Which.ArtistName.Should().Be("Original");
        (await ReadStatusAsync())["a.mp3"].Should().Be(0);
    }

    [Fact]
    public async Task Commit_1500FilesWithConnections_Succeeds()
    {
        var filenames = Enumerable.Range(0, 1500).Select(i => $"song-{i:D4}.mp3").ToArray();
        var store = await CreateStoreWithPendingAsync(filenames);
        await _database.SeedConnectionsAsync(("song-0000.mp3", 9, "Stale"), ("song-1499.mp3", 9, "Stale"));
        var connections = filenames.SelectMany(f => new[] { Connection(f, 1, "Main"), Connection(f, 2, "Feat") }).ToArray();

        await store.CommitTrackBatchAsync(filenames, connections);

        (await ReadRowsAsync()).Should().HaveCount(3000).And.NotContain(r => r.ArtistName == "Stale");
        (await store.GetPendingFilenamesAsync()).Should().BeEmpty();
        (await store.GetSummaryAsync()).ProcessedSongs.Should().Be(1500);
    }

    [Fact]
    public async Task Commit_EmptyBatch_IsNoOpWithoutCreatingAContext()
    {
        var factory = Substitute.For<IDbContextFactory<ConCalDbContext>>();
        var store = new ConnectionsStore(factory, ConnectionsStoreTestFactory.OptionsFor(_database.FilePath));

        await store.CommitTrackBatchAsync([], []);

        factory.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Commit_EmptyBatchWithConnections_ThrowsArgumentException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.CommitTrackBatchAsync([], [Connection("a.mp3", 1, "A")]);

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("connections");
    }

    [Fact]
    public async Task Commit_NullBatchFilenames_ThrowsArgumentNullException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.CommitTrackBatchAsync(null!, []);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("batchFilenames");
    }

    [Fact]
    public async Task Commit_NullConnections_ThrowsArgumentNullException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.CommitTrackBatchAsync(["a.mp3"], null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("connections");
    }

    [Fact]
    public async Task Commit_NullBatchFilename_ThrowsArgumentException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.CommitTrackBatchAsync(["a.mp3", null!], []);

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("batchFilenames");
    }

    [Fact]
    public async Task Commit_NullConnection_ThrowsArgumentException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.CommitTrackBatchAsync(["a.mp3"], [Connection("a.mp3", 1, "A"), null!]);

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("connections");
    }

    private async Task<List<Row>> ReadRowsAsync()
    {
        await using var connection = _database.OpenConnection();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT title, file_path, directory_path, album, is_collection, artist_name, artist_rank_order, artist_type " +
            "FROM song_artist_connections ORDER BY file_path, artist_rank_order;";
        await using var reader = await command.ExecuteReaderAsync();
        List<Row> rows = [];
        while (await reader.ReadAsync())
        {
            rows.Add(new Row(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetInt64(4), reader.GetString(5), reader.GetInt64(6), reader.GetString(7)));
        }

        return rows;
    }

    private async Task<Dictionary<string, int>> ReadStatusAsync()
    {
        await using var context = _database.CreateContext();
        return await context.ProcessingStatus.ToDictionaryAsync(p => p.Filename, p => p.Processed, StringComparer.Ordinal);
    }
}
