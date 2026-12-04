using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Tests.Llm.TestSupport;
using ConCal.Tests.Observability.TestSupport;

namespace ConCal.Tests.Observability;

public sealed class StageProgressTrackerTests
{
    private readonly ManualTimeProvider _time = new();
    private readonly RecordingReporter _reporter = new();

    public static TheoryData<int, int> CadenceMatrix()
    {
        var data = new TheoryData<int, int>();
        foreach (var n in new[] { 1, 2, 3, 5 })
        {
            foreach (var total in new[] { 1, 4, 5, 7 })
            {
                data.Add(n, total);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(CadenceMatrix))]
    public void OnBatchCompleted_ReportsEveryNthAndFinalBatch_Once(int everyN, int total)
    {
        var telemetry = new StageTelemetry(total, total);
        var tracker = CreateTracker(PipelineStage.CreditDecomposition, telemetry, everyN);

        for (var i = 0; i < total; i++)
        {
            telemetry.RecordSuccess(retryCount: 0, itemsResolved: 1);
            tracker.OnBatchCompleted();
        }

        var expected = Enumerable.Range(1, total).Where(c => c % everyN == 0 || c == total).ToArray();
        PrintedBatchNumbers(total).Should().Equal(expected);
        _reporter.Entries.Should().OnlyContain(e => e.Level == ConCalLogLevel.Information);
    }

    [Fact]
    public async Task OnBatchCompleted_ConcurrentCallers_PrintEachReportedBatchExactlyOnce()
    {
        const int total = 400;
        const int everyN = 7;
        var telemetry = new StageTelemetry(total, total);
        var tracker = CreateTracker(PipelineStage.AlbumCurators, telemetry, everyN);
        using var start = new ManualResetEventSlim(false);

        var workers = Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            start.Wait();
            for (var i = 0; i < total / 8; i++)
            {
                telemetry.RecordSuccess(retryCount: 0, itemsResolved: 1);
                tracker.OnBatchCompleted();
            }
        })).ToArray();
        start.Set();
        await Task.WhenAll(workers);

        var expected = Enumerable.Range(1, total).Where(c => c % everyN == 0 || c == total).ToArray();
        PrintedBatchNumbers(total).Should().Equal(expected);
    }

    [Fact]
    public void OnBatchCompleted_ComputesElapsedAndEtaFromInjectedTime()
    {
        var telemetry = new StageTelemetry(totalBatches: 4, itemsTotal: 40);
        var tracker = CreateTracker(PipelineStage.CreditDecomposition, telemetry, everyN: 1, cachedCount: 12);

        _time.Advance(TimeSpan.FromSeconds(30));
        telemetry.RecordSuccess(retryCount: 1, itemsResolved: 10);
        tracker.OnBatchCompleted();
        _time.Advance(TimeSpan.FromSeconds(30));
        telemetry.RecordFailure(retryCount: 2);
        tracker.OnBatchCompleted();

        tracker.Elapsed.Should().Be(TimeSpan.FromMinutes(1));
        _reporter.Messages.Should().Equal(
            "Stage 1A (credits) batch 1/4 | resolved 10 (cached 12) | retries 1 | failed 0 | elapsed 00:00:30 | ETA 00:01:30",
            "Stage 1A (credits) batch 2/4 | resolved 10 (cached 12) | retries 3 | failed 1 | elapsed 00:01:00 | ETA 00:01:00");
    }

    [Fact]
    public void OnBatchCompleted_TrackStage_ReportsRunningThroughput()
    {
        var telemetry = new StageTelemetry(totalBatches: 3, itemsTotal: 90);
        var tracker = CreateTracker(PipelineStage.TrackAssembly, telemetry, everyN: 1);

        _time.Advance(TimeSpan.FromMinutes(1));
        telemetry.RecordSuccess(retryCount: 0, itemsResolved: 30);
        tracker.OnBatchCompleted();
        _time.Advance(TimeSpan.FromMinutes(2));
        telemetry.RecordNoLlmBatch(itemsResolved: 30);
        tracker.OnBatchCompleted();

        _reporter.Messages.Should().Equal(
            "Stage 1C (tracks) batch 1/3 | tracks 30/90 (33.3%) | 30.0 tracks/min | retries 0 | failed 0 | elapsed 00:01:00 | ETA 00:02:00",
            "Stage 1C (tracks) batch 2/3 | tracks 60/90 (66.7%) | 20.0 tracks/min | retries 0 | failed 0 | elapsed 00:03:00 | ETA 00:01:30");
    }

    [Fact]
    public void OnBatchCompleted_ZeroElapsed_PrintsNotApplicableThroughput()
    {
        var telemetry = new StageTelemetry(totalBatches: 1, itemsTotal: 5);
        var tracker = CreateTracker(PipelineStage.TrackAssembly, telemetry, everyN: 1);

        telemetry.RecordSuccess(retryCount: 0, itemsResolved: 5);
        tracker.OnBatchCompleted();

        _reporter.Messages.Should().ContainSingle().Which.Should().Contain("| n/a tracks/min |");
    }

    [Fact]
    public void Constructor_CapturesStartAtConstruction()
    {
        _time.Advance(TimeSpan.FromHours(1));
        var tracker = CreateTracker(PipelineStage.TrackAssembly, new StageTelemetry(1, 1), everyN: 1);

        _time.Advance(TimeSpan.FromSeconds(5));

        tracker.Elapsed.Should().Be(TimeSpan.FromSeconds(5));
        tracker.Stage.Should().Be(PipelineStage.TrackAssembly);
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var telemetry = new StageTelemetry(1, 1);
        var formatter = new ProgressFormatter();
        var stage = PipelineStage.CreditDecomposition;

        ((Action)(() => _ = new StageProgressTracker(stage, null!, _time, 1, _reporter, formatter)))
            .Should().Throw<ArgumentNullException>();
        ((Action)(() => _ = new StageProgressTracker(stage, telemetry, null!, 1, _reporter, formatter)))
            .Should().Throw<ArgumentNullException>();
        ((Action)(() => _ = new StageProgressTracker(stage, telemetry, _time, 0, _reporter, formatter)))
            .Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => _ = new StageProgressTracker(stage, telemetry, _time, 1, null!, formatter)))
            .Should().Throw<ArgumentNullException>();
        ((Action)(() => _ = new StageProgressTracker(stage, telemetry, _time, 1, _reporter, null!)))
            .Should().Throw<ArgumentNullException>();
        ((Action)(() => _ = new StageProgressTracker(stage, telemetry, _time, 1, _reporter, formatter, cachedCount: -1)))
            .Should().Throw<ArgumentOutOfRangeException>();
    }

    private StageProgressTracker CreateTracker(
        PipelineStage stage, StageTelemetry telemetry, int everyN, int cachedCount = 0) =>
        new(stage, telemetry, _time, everyN, _reporter, new ProgressFormatter(), cachedCount);

    private int[] PrintedBatchNumbers(int total) =>
    [
        .. _reporter.Messages.Select(m =>
        {
            var start = m.IndexOf(" batch ", StringComparison.Ordinal) + " batch ".Length;
            var end = m.IndexOf($"/{total} ", start, StringComparison.Ordinal);
            return int.Parse(m[start..end], System.Globalization.CultureInfo.InvariantCulture);
        }),
    ];
}
