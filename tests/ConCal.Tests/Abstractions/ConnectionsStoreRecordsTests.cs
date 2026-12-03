using ConCal.Abstractions;

namespace ConCal.Tests.Abstractions;

public sealed class ConnectionsStoreRecordsTests
{
    // ---- SyncStatusResult ----

    [Fact]
    public void SyncStatusResult_Shape_IsFrozen()
    {
        RecordShape.AssertPositional(
            typeof(SyncStatusResult),
            (typeof(int), "TotalSongs"),
            (typeof(int), "NewlyAdded"),
            (typeof(int), "AlreadyProcessed"),
            (typeof(int), "PendingCount"));
    }

    [Fact]
    public void SyncStatusResult_Construction_ExposesAllPositionalValues()
    {
        var result = new SyncStatusResult(100, 10, 85, 15);

        result.TotalSongs.Should().Be(100);
        result.NewlyAdded.Should().Be(10);
        result.AlreadyProcessed.Should().Be(85);
        result.PendingCount.Should().Be(15);
    }

    [Fact]
    public void SyncStatusResult_SameValues_AreEqual()
    {
        var a = new SyncStatusResult(100, 10, 85, 15);
        var b = new SyncStatusResult(100, 10, 85, 15);

        a.Should().Be(b);
        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Theory]
    [InlineData(99, 10, 85, 15)]
    [InlineData(100, 11, 85, 15)]
    [InlineData(100, 10, 84, 15)]
    [InlineData(100, 10, 85, 16)]
    public void SyncStatusResult_AnyFieldDiffers_AreNotEqual(int total, int added, int processed, int pending)
    {
        var baseline = new SyncStatusResult(100, 10, 85, 15);

        new SyncStatusResult(total, added, processed, pending).Should().NotBe(baseline);
    }

    // ---- ConnectionStoreSummary ----

    [Fact]
    public void ConnectionStoreSummary_Shape_IsFrozen()
    {
        RecordShape.AssertPositional(
            typeof(ConnectionStoreSummary),
            (typeof(int), "TotalSongs"),
            (typeof(int), "ProcessedSongs"),
            (typeof(int), "PendingSongs"),
            (typeof(int), "TotalConnections"),
            (typeof(int), "DistinctArtists"));
    }

    [Fact]
    public void ConnectionStoreSummary_Construction_ExposesAllPositionalValues()
    {
        var summary = new ConnectionStoreSummary(100, 90, 10, 250, 75);

        summary.TotalSongs.Should().Be(100);
        summary.ProcessedSongs.Should().Be(90);
        summary.PendingSongs.Should().Be(10);
        summary.TotalConnections.Should().Be(250);
        summary.DistinctArtists.Should().Be(75);
    }

    [Fact]
    public void ConnectionStoreSummary_SameValues_AreEqual()
    {
        var a = new ConnectionStoreSummary(100, 90, 10, 250, 75);
        var b = new ConnectionStoreSummary(100, 90, 10, 250, 75);

        a.Should().Be(b);
        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Theory]
    [InlineData(101, 90, 10, 250, 75)]
    [InlineData(100, 91, 10, 250, 75)]
    [InlineData(100, 90, 11, 250, 75)]
    [InlineData(100, 90, 10, 251, 75)]
    [InlineData(100, 90, 10, 250, 76)]
    public void ConnectionStoreSummary_AnyFieldDiffers_AreNotEqual(
        int total, int processed, int pending, int connections, int artists)
    {
        var baseline = new ConnectionStoreSummary(100, 90, 10, 250, 75);

        new ConnectionStoreSummary(total, processed, pending, connections, artists).Should().NotBe(baseline);
    }
}
