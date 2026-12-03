using ConCal.Abstractions;
using ConCal.Domain;

namespace ConCal.Tests.Abstractions;

public sealed class ConnectionsStoreSubstitutionTests
{
    private readonly IConnectionsStore _store = Substitute.For<IConnectionsStore>();
    private readonly CancellationToken _token = new CancellationTokenSource().Token;

    [Fact]
    public async Task InitializeAsync_Substituted_CompletesAndIsReceived()
    {
        _store.InitializeAsync(_token).Returns(Task.CompletedTask);

        await _store.InitializeAsync(_token);

        await _store.Received(1).InitializeAsync(_token);
    }

    [Fact]
    public async Task InitializeAsync_CalledWithoutToken_UsesDefaultToken()
    {
        await _store.InitializeAsync();

        await _store.Received(1).InitializeAsync(CancellationToken.None);
    }

    [Fact]
    public async Task SyncProcessingStatusAsync_Substituted_ReturnsConfiguredResult()
    {
        IReadOnlyCollection<string> filenames = ["/a.mp3", "/b.mp3"];
        var expected = new SyncStatusResult(2, 1, 1, 1);
        _store.SyncProcessingStatusAsync(filenames, _token).Returns(expected);

        var result = await _store.SyncProcessingStatusAsync(filenames, _token);

        result.Should().Be(expected);
        await _store.Received(1).SyncProcessingStatusAsync(filenames, _token);
    }

    [Fact]
    public async Task GetPendingFilenamesAsync_Substituted_ReturnsConfiguredSet()
    {
        IReadOnlySet<string> pending = new HashSet<string> { "/a.mp3" };
        _store.GetPendingFilenamesAsync(_token).Returns(pending);

        var result = await _store.GetPendingFilenamesAsync(_token);

        result.Should().BeSameAs(pending);
        await _store.Received(1).GetPendingFilenamesAsync(_token);
    }

    [Fact]
    public async Task GetCachedCreditsAsync_Substituted_ReturnsConfiguredDictionary()
    {
        IReadOnlyCollection<string> keys = ["a & b"];
        IReadOnlyDictionary<string, CreditDecomposition> cached = new Dictionary<string, CreditDecomposition>
        {
            ["a & b"] = new("a & b", "A & B", ["A", "B"], []),
        };
        _store.GetCachedCreditsAsync(keys, _token).Returns(cached);

        var result = await _store.GetCachedCreditsAsync(keys, _token);

        result.Should().BeSameAs(cached);
        await _store.Received(1).GetCachedCreditsAsync(keys, _token);
    }

    [Fact]
    public async Task UpsertCreditDecompositionsAsync_Substituted_IsReceivedWithArguments()
    {
        IReadOnlyCollection<CreditDecomposition> decompositions = [new("a", "A", ["A"], [])];
        _store.UpsertCreditDecompositionsAsync(decompositions, _token).Returns(Task.CompletedTask);

        await _store.UpsertCreditDecompositionsAsync(decompositions, _token);

        await _store.Received(1).UpsertCreditDecompositionsAsync(decompositions, _token);
    }

    [Fact]
    public async Task GetCachedAlbumsAsync_Substituted_ReturnsConfiguredDictionary()
    {
        IReadOnlyCollection<string> keys = ["late night tales"];
        IReadOnlyDictionary<string, AlbumCuratorResult> cached = new Dictionary<string, AlbumCuratorResult>
        {
            ["late night tales"] = new("late night tales", "Late Night Tales", ["Bonobo"]),
        };
        _store.GetCachedAlbumsAsync(keys, _token).Returns(cached);

        var result = await _store.GetCachedAlbumsAsync(keys, _token);

        result.Should().BeSameAs(cached);
        await _store.Received(1).GetCachedAlbumsAsync(keys, _token);
    }

    [Fact]
    public async Task UpsertAlbumCuratorsAsync_Substituted_IsReceivedWithArguments()
    {
        IReadOnlyCollection<AlbumCuratorResult> results = [new("k", "K", ["Curator"])];
        _store.UpsertAlbumCuratorsAsync(results, _token).Returns(Task.CompletedTask);

        await _store.UpsertAlbumCuratorsAsync(results, _token);

        await _store.Received(1).UpsertAlbumCuratorsAsync(results, _token);
    }

    [Fact]
    public async Task CommitTrackBatchAsync_Substituted_IsReceivedWithArguments()
    {
        IReadOnlyCollection<string> batch = ["/a.mp3"];
        IReadOnlyCollection<SongArtistConnection> connections =
        [
            new("Song", "/a.mp3", "/", "Album", false, "Artist", 1, ArtistType.MainArtist),
        ];
        _store.CommitTrackBatchAsync(batch, connections, _token).Returns(Task.CompletedTask);

        await _store.CommitTrackBatchAsync(batch, connections, _token);

        await _store.Received(1).CommitTrackBatchAsync(batch, connections, _token);
    }

    [Fact]
    public async Task GetArtistNameFrequenciesAsync_Substituted_ReturnsConfiguredDictionary()
    {
        IReadOnlyDictionary<string, int> frequencies = new Dictionary<string, int> { ["Björk"] = 3 };
        _store.GetArtistNameFrequenciesAsync(_token).Returns(frequencies);

        var result = await _store.GetArtistNameFrequenciesAsync(_token);

        result.Should().BeSameAs(frequencies);
        await _store.Received(1).GetArtistNameFrequenciesAsync(_token);
    }

    [Fact]
    public async Task ApplyArtistRenamesAsync_Substituted_ReturnsConfiguredUpdatedRowCount()
    {
        IReadOnlyDictionary<string, string> renameMap = new Dictionary<string, string> { ["Bjork"] = "Björk" };
        _store.ApplyArtistRenamesAsync(renameMap, _token).Returns(7);

        var updated = await _store.ApplyArtistRenamesAsync(renameMap, _token);

        updated.Should().Be(7);
        await _store.Received(1).ApplyArtistRenamesAsync(renameMap, _token);
    }

    [Fact]
    public async Task GetSummaryAsync_Substituted_ReturnsConfiguredSummary()
    {
        var summary = new ConnectionStoreSummary(10, 8, 2, 25, 12);
        _store.GetSummaryAsync(_token).Returns(summary);

        var result = await _store.GetSummaryAsync(_token);

        result.Should().Be(summary);
        await _store.Received(1).GetSummaryAsync(_token);
    }

    [Fact]
    public async Task AllMembers_CalledWithoutToken_UseDefaultToken()
    {
        IReadOnlyCollection<string> strings = ["x"];

        await _store.SyncProcessingStatusAsync(strings);
        await _store.GetPendingFilenamesAsync();
        await _store.GetCachedCreditsAsync(strings);
        await _store.UpsertCreditDecompositionsAsync([]);
        await _store.GetCachedAlbumsAsync(strings);
        await _store.UpsertAlbumCuratorsAsync([]);
        await _store.CommitTrackBatchAsync(strings, []);
        await _store.GetArtistNameFrequenciesAsync();
        await _store.ApplyArtistRenamesAsync(new Dictionary<string, string>());
        await _store.GetSummaryAsync();

        await _store.Received(1).SyncProcessingStatusAsync(strings, CancellationToken.None);
        await _store.Received(1).GetPendingFilenamesAsync(CancellationToken.None);
        await _store.Received(1).GetCachedCreditsAsync(strings, CancellationToken.None);
        await _store.Received(1).UpsertCreditDecompositionsAsync(Arg.Any<IReadOnlyCollection<CreditDecomposition>>(), CancellationToken.None);
        await _store.Received(1).GetCachedAlbumsAsync(strings, CancellationToken.None);
        await _store.Received(1).UpsertAlbumCuratorsAsync(Arg.Any<IReadOnlyCollection<AlbumCuratorResult>>(), CancellationToken.None);
        await _store.Received(1).CommitTrackBatchAsync(strings, Arg.Any<IReadOnlyCollection<SongArtistConnection>>(), CancellationToken.None);
        await _store.Received(1).GetArtistNameFrequenciesAsync(CancellationToken.None);
        await _store.Received(1).ApplyArtistRenamesAsync(Arg.Any<IReadOnlyDictionary<string, string>>(), CancellationToken.None);
        await _store.Received(1).GetSummaryAsync(CancellationToken.None);
    }
}
