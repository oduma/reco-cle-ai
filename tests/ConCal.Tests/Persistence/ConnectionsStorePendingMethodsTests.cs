using ConCal.Domain;
using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;

namespace ConCal.Tests.Persistence;

/// <summary>
/// Temporary: pins the members delivered by later Sub-Issues (#112–#114) as <see cref="NotImplementedException"/>
/// stubs. Delete each test when its member gains real behaviour tests.
/// </summary>
[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStorePendingMethodsTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new();

    private readonly ConnectionsStore _store;

    public ConnectionsStorePendingMethodsTests() => _store = ConnectionsStoreTestFactory.Create(_database);

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task GetCachedCreditsAsync_NotYetImplemented() =>
        await FluentActions.Awaiting(() => _store.GetCachedCreditsAsync([]))
            .Should().ThrowAsync<NotImplementedException>();

    [Fact]
    public async Task UpsertCreditDecompositionsAsync_NotYetImplemented() =>
        await FluentActions.Awaiting(() => _store.UpsertCreditDecompositionsAsync(Array.Empty<CreditDecomposition>()))
            .Should().ThrowAsync<NotImplementedException>();

    [Fact]
    public async Task GetCachedAlbumsAsync_NotYetImplemented() =>
        await FluentActions.Awaiting(() => _store.GetCachedAlbumsAsync([]))
            .Should().ThrowAsync<NotImplementedException>();

    [Fact]
    public async Task UpsertAlbumCuratorsAsync_NotYetImplemented() =>
        await FluentActions.Awaiting(() => _store.UpsertAlbumCuratorsAsync(Array.Empty<AlbumCuratorResult>()))
            .Should().ThrowAsync<NotImplementedException>();

    [Fact]
    public async Task CommitTrackBatchAsync_NotYetImplemented() =>
        await FluentActions.Awaiting(() => _store.CommitTrackBatchAsync([], Array.Empty<SongArtistConnection>()))
            .Should().ThrowAsync<NotImplementedException>();

    [Fact]
    public async Task GetArtistNameFrequenciesAsync_NotYetImplemented() =>
        await FluentActions.Awaiting(() => _store.GetArtistNameFrequenciesAsync())
            .Should().ThrowAsync<NotImplementedException>();

    [Fact]
    public async Task ApplyArtistRenamesAsync_NotYetImplemented() =>
        await FluentActions.Awaiting(() => _store.ApplyArtistRenamesAsync(new Dictionary<string, string>()))
            .Should().ThrowAsync<NotImplementedException>();
}
