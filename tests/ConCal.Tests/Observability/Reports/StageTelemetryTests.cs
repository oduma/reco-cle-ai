using ConCal.Observability.Reports;

namespace ConCal.Tests.Observability.Reports;

public sealed class StageTelemetryTests
{
    [Fact]
    public void NewTelemetry_HasTotalsAndZeroCounters()
    {
        var telemetry = new StageTelemetry(totalBatches: 7, itemsTotal: 70);

        telemetry.Snapshot().Should().Be(new StageTelemetrySnapshot(
            Requests: 0, Retries: 0, FailedBatches: 0, CompletedBatches: 0, TotalBatches: 7, ItemsResolved: 0, ItemsTotal: 70));
    }

    [Fact]
    public void MixedRecords_ProduceExactCounts()
    {
        var telemetry = new StageTelemetry(totalBatches: 6, itemsTotal: 100);

        telemetry.RecordSuccess(retryCount: 2, itemsResolved: 10);
        telemetry.RecordSuccess(retryCount: 0, itemsResolved: 5);
        telemetry.RecordFailure(retryCount: 3);
        telemetry.RecordNoLlmBatch(itemsResolved: 4);
        telemetry.RecordNoLlmBatch(itemsResolved: 0);
        telemetry.RecordFailure(retryCount: 0);

        telemetry.Snapshot().Should().Be(new StageTelemetrySnapshot(
            Requests: 4, Retries: 5, FailedBatches: 2, CompletedBatches: 6, TotalBatches: 6, ItemsResolved: 19, ItemsTotal: 100));
        telemetry.Requests.Should().Be(4);
        telemetry.Retries.Should().Be(5);
        telemetry.FailedBatches.Should().Be(2);
        telemetry.CompletedBatches.Should().Be(6);
        telemetry.TotalBatches.Should().Be(6);
        telemetry.ItemsResolved.Should().Be(19);
        telemetry.ItemsTotal.Should().Be(100);
    }

    [Fact]
    public void Snapshot_IsDetachedFromLaterRecords()
    {
        var telemetry = new StageTelemetry(totalBatches: 2, itemsTotal: 2);
        telemetry.RecordSuccess(retryCount: 1, itemsResolved: 1);

        var snapshot = telemetry.Snapshot();
        telemetry.RecordSuccess(retryCount: 1, itemsResolved: 1);

        snapshot.CompletedBatches.Should().Be(1);
        snapshot.Requests.Should().Be(1);
        telemetry.Snapshot().CompletedBatches.Should().Be(2);
    }

    [Fact]
    public async Task ParallelRecords_FromEightTasks_AreCountedExactly()
    {
        const int tasks = 8;
        const int perTask = 1_000;
        var telemetry = new StageTelemetry(totalBatches: tasks * perTask * 3, itemsTotal: 0);
        using var start = new ManualResetEventSlim(false);

        var workers = Enumerable.Range(0, tasks).Select(_ => Task.Run(() =>
        {
            start.Wait();
            for (var i = 0; i < perTask; i++)
            {
                telemetry.RecordSuccess(retryCount: 2, itemsResolved: 3);
                telemetry.RecordFailure(retryCount: 1);
                telemetry.RecordNoLlmBatch(itemsResolved: 1);
            }
        })).ToArray();
        start.Set();
        await Task.WhenAll(workers);

        var snapshot = telemetry.Snapshot();
        snapshot.Requests.Should().Be(tasks * perTask * 2);
        snapshot.Retries.Should().Be(tasks * perTask * 3);
        snapshot.FailedBatches.Should().Be(tasks * perTask);
        snapshot.CompletedBatches.Should().Be(tasks * perTask * 3);
        snapshot.ItemsResolved.Should().Be(tasks * perTask * 4);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void Constructor_RejectsNegativeTotals(int totalBatches, int itemsTotal)
    {
        var act = () => new StageTelemetry(totalBatches, itemsTotal);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Records_RejectNegativeArguments()
    {
        var telemetry = new StageTelemetry(1, 1);

        ((Action)(() => telemetry.RecordSuccess(-1, 0))).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => telemetry.RecordSuccess(0, -1))).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => telemetry.RecordFailure(-1))).Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => telemetry.RecordNoLlmBatch(-1))).Should().Throw<ArgumentOutOfRangeException>();
        telemetry.Snapshot().CompletedBatches.Should().Be(0);
    }
}
