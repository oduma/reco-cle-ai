using ConCal.Domain;
using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStoreAlbumCacheTests : IDisposable
{
    private const string SelectCuratorsJson = "SELECT curators_json FROM album_curator_cache WHERE album_key = $key;";

    private const string SelectRawAlbum = "SELECT raw_album FROM album_curator_cache WHERE album_key = $key;";

    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private static AlbumCuratorResult Album(string key, string raw, params string[] curators) => new(key, raw, curators);

    [Fact]
    public async Task Upsert_ThenLookup_RoundTripsUnicodeAndPreservesOrder()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        var album = Album("ágætis byrjun", "Ágætis byrjun", "Sigur Rós", "Björk", "坂本龍一");

        await store.UpsertAlbumCuratorsAsync([album]);
        var cached = await store.GetCachedAlbumsAsync([album.AlbumKey]);

        var result = cached[album.AlbumKey];
        result.AlbumKey.Should().Be(album.AlbumKey);
        result.RawAlbum.Should().Be("Ágætis byrjun");
        result.Curators.Should().Equal("Sigur Rós", "Björk", "坂本龍一");
        (await _database.ExecuteScalarAsync(SelectCuratorsJson, album.AlbumKey))
            .Should().Be("[\"Sigur Rós\",\"Björk\",\"坂本龍一\"]");
    }

    [Fact]
    public async Task Upsert_EmptyCurators_AreStoredAsEmptyJsonArray()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        await store.UpsertAlbumCuratorsAsync([Album("k", "K")]);

        (await _database.ExecuteScalarAsync(SelectCuratorsJson, "k")).Should().Be("[]");
        (await store.GetCachedAlbumsAsync(["k"]))["k"].Curators.Should().BeEmpty();
    }

    [Fact]
    public async Task Lookup_MissingAndDuplicateKeys_ReturnsOnlyStoredKeysOnce()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await store.UpsertAlbumCuratorsAsync([Album("a", "A", "C")]);

        var cached = await store.GetCachedAlbumsAsync(["a", "a", "missing"]);

        cached.Keys.Should().Equal("a");
    }

    [Fact]
    public async Task Lookup_IsOrdinal()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await store.UpsertAlbumCuratorsAsync([Album("abc", "abc", "x")]);

        var cached = await store.GetCachedAlbumsAsync(["ABC"]);

        cached.Should().BeEmpty();
        (await store.GetCachedAlbumsAsync(["abc"])).ContainsKey("ABC").Should().BeFalse();
    }

    [Fact]
    public async Task Upsert_ExistingKey_UpdatesRawTextAndJsonWithoutAddingRows()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await store.UpsertAlbumCuratorsAsync([Album("k", "Old", "Old C")]);

        await store.UpsertAlbumCuratorsAsync([Album("k", "New", "New A", "New B")]);

        (await CountRowsAsync()).Should().Be(1);
        (await _database.ExecuteScalarAsync(SelectRawAlbum, "k")).Should().Be("New");
        (await _database.ExecuteScalarAsync(SelectCuratorsJson, "k")).Should().Be("[\"New A\",\"New B\"]");
    }

    [Fact]
    public async Task Upsert_IntraBatchDuplicateKeys_LastOneWins()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        await store.UpsertAlbumCuratorsAsync([Album("k", "First", "1"), Album("other", "O"), Album("k", "Last", "2")]);

        (await CountRowsAsync()).Should().Be(2);
        var cached = await store.GetCachedAlbumsAsync(["k"]);
        cached["k"].RawAlbum.Should().Be("Last");
        cached["k"].Curators.Should().Equal("2");
    }

    [Fact]
    public async Task Upsert_SameBatchTwice_IsIdempotent()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        AlbumCuratorResult[] batch = [Album("a", "A", "C1"), Album("b", "B")];

        await store.UpsertAlbumCuratorsAsync(batch);
        await store.UpsertAlbumCuratorsAsync(batch);

        (await CountRowsAsync()).Should().Be(2);
        (await store.GetCachedAlbumsAsync(["a", "b"])).Should().HaveCount(2);
    }

    [Fact]
    public async Task Upsert_1500Keys_ThenLookupInOneCall_ReturnsAll()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        var albums = Enumerable.Range(0, 1500).Select(i => Album($"album-{i:D4}", $"Album {i}", $"Curator {i}")).ToArray();
        await store.UpsertAlbumCuratorsAsync(albums[..700]);

        await store.UpsertAlbumCuratorsAsync(albums);
        var cached = await store.GetCachedAlbumsAsync(albums.Select(a => a.AlbumKey).ToArray());

        cached.Should().HaveCount(1500);
        cached["album-1499"].Curators.Should().Equal("Curator 1499");
        (await CountRowsAsync()).Should().Be(1500);
    }

    [Fact]
    public async Task Lookup_CorruptStoredJson_ThrowsInvalidOperationException()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.ExecuteNonQueryAsync(
            "INSERT INTO album_curator_cache (album_key, raw_album, curators_json) VALUES ('bad', 'Bad', '[oops');");

        var act = () => store.GetCachedAlbumsAsync(["bad"]);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Lookup_EmptyKeys_ReturnsEmptyWithoutCreatingAContext()
    {
        var factory = Substitute.For<IDbContextFactory<ConCalDbContext>>();
        var store = new ConnectionsStore(factory, ConnectionsStoreTestFactory.OptionsFor(_database.FilePath));

        var cached = await store.GetCachedAlbumsAsync([]);

        cached.Should().BeEmpty();
        factory.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Upsert_EmptyCollection_IsNoOpWithoutCreatingAContext()
    {
        var factory = Substitute.For<IDbContextFactory<ConCalDbContext>>();
        var store = new ConnectionsStore(factory, ConnectionsStoreTestFactory.OptionsFor(_database.FilePath));

        await store.UpsertAlbumCuratorsAsync([]);

        factory.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Upsert_EmptyCollection_LeavesDatabaseUntouched()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await store.UpsertAlbumCuratorsAsync([Album("k", "K", "C")]);

        await store.UpsertAlbumCuratorsAsync([]);

        (await CountRowsAsync()).Should().Be(1);
        (await _database.ExecuteScalarAsync(SelectRawAlbum, "k")).Should().Be("K");
    }

    [Fact]
    public async Task Lookup_NullCollection_ThrowsArgumentNullException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.GetCachedAlbumsAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("albumKeys");
    }

    [Fact]
    public async Task Lookup_NullKey_ThrowsArgumentException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.GetCachedAlbumsAsync([null!]);

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("albumKeys");
    }

    [Fact]
    public async Task Upsert_NullCollection_ThrowsArgumentNullException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.UpsertAlbumCuratorsAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("results");
    }

    public static TheoryData<string, AlbumCuratorResult?> InvalidAlbums => new()
    {
        { "null element", null },
        { "null key", new AlbumCuratorResult(null!, "R", []) },
        { "null raw album", new AlbumCuratorResult("k", null!, []) },
        { "null curator list", new AlbumCuratorResult("k", "R", null!) },
        { "null curator", new AlbumCuratorResult("k", "R", ["C", null!]) },
    };

    [Theory]
    [MemberData(nameof(InvalidAlbums))]
    public async Task Upsert_InvalidElement_ThrowsArgumentExceptionAndWritesNothing(
        string because, AlbumCuratorResult? invalid)
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var act = () => store.UpsertAlbumCuratorsAsync([Album("valid", "V", "C"), invalid!]);

        (await act.Should().ThrowAsync<ArgumentException>(because)).WithParameterName("results");
        (await CountRowsAsync()).Should().Be(0);
    }

    private async Task<int> CountRowsAsync()
    {
        await using var context = _database.CreateContext();
        return await context.AlbumCuratorCache.CountAsync();
    }
}
