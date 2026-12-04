using ConCal.Abstractions;
using ConCal.Tests.Persistence.TestSupport;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStoreSummaryTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task GetSummaryAsync_EmptyMigratedDatabase_ReturnsAllZeros()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var summary = await store.GetSummaryAsync();

        summary.Should().Be(new ConnectionStoreSummary(0, 0, 0, 0, 0));
    }

    [Fact]
    public async Task GetSummaryAsync_MixedData_ReturnsExactCounts()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedProcessingStatusAsync(("a.mp3", 1), ("b.mp3", 1), ("c.mp3", 0), ("d.mp3", 0), ("e.mp3", 0));
        await _database.SeedConnectionsAsync(
            ("a.mp3", 1, "Miles Davis"),
            ("a.mp3", 2, "John Coltrane"),
            ("b.mp3", 1, "Miles Davis"),
            ("b.mp3", 2, "miles davis"));

        var summary = await store.GetSummaryAsync();

        summary.Should().Be(new ConnectionStoreSummary(
            TotalSongs: 5, ProcessedSongs: 2, PendingSongs: 3, TotalConnections: 4, DistinctArtists: 3));
    }

    [Fact]
    public async Task GetSummaryAsync_CaseVariantArtistNames_CountAsDistinct()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedConnectionsAsync(("x.mp3", 1, "ABBA"), ("y.mp3", 1, "Abba"), ("z.mp3", 1, "abba"));

        var summary = await store.GetSummaryAsync();

        summary.DistinctArtists.Should().Be(3);
        summary.TotalConnections.Should().Be(3);
    }
}
