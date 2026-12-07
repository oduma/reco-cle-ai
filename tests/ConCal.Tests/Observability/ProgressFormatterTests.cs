using System.Globalization;
using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Tests.Observability.Reports;

namespace ConCal.Tests.Observability;

public sealed class ProgressFormatterTests
{
    private readonly ProgressFormatter _formatter = new();

    [Fact]
    public void FormatStartupSummary_ProducesExactBlock()
    {
        var lines = _formatter.FormatStartupSummary(ReportSamples.Startup());

        lines.Should().Equal(
            "Startup Summary",
            "  Config files loaded : appsettings.json, appsettings.Local.json",
            @"  Clementine DB       : C:\music\clementine.db",
            @"  Output DB           : C:\out\music_connections.db",
            "  Model               : gemini-2.5-flash",
            "  Library songs       : 1,234 total | 1,000 processed | 234 pending | 5 orphaned pending",
            "  Unique credits      : 10 cached | 5 uncached",
            "  Unique albums       : 3 cached | 2 uncached");
    }

    [Fact]
    public void FormatStartupSummary_NoConfigFiles_PrintsNone()
    {
        var lines = _formatter.FormatStartupSummary(ReportSamples.Startup(configFiles: []));

        lines[1].Should().Be("  Config files loaded : (none)");
    }

    [Fact]
    public void FormatStartupSummary_SanitizesAnsiAndBidiInPathsAndConfigFiles()
    {
        var summary = ReportSamples.Startup(
            clementineDbPath: "C:\\mu\u001b[31msic\u202e\\clem.db",
            outputDbPath: "C:\\out\u001b]0;title\u0007\\o\u2066ut.db\r\nX",
            configFiles: ["apps\u001b[2Jettings.json", "\u202bLocal.json"]);

        var lines = _formatter.FormatStartupSummary(summary);

        lines[1].Should().Be("  Config files loaded : appsettings.json, Local.json");
        lines[2].Should().Be(@"  Clementine DB       : C:\music\clem.db");
        lines[3].Should().Be(@"  Output DB           : C:\out\out.db  X");
        lines.Should().AllSatisfy(l => l.Should().NotContain("\u001b").And.NotContain("\u202e").And.NotContain("\n"));
    }

    [Fact]
    public void FormatStartupSummary_UsesInvariantCulture_UnderGermanCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            CultureInfo.CurrentUICulture = new CultureInfo("de-DE");

            var lines = _formatter.FormatStartupSummary(ReportSamples.Startup());
            var progress = _formatter.FormatStageProgress(
                PipelineStage.TrackAssembly, 1, new StageTelemetrySnapshot(1, 0, 0, 1, 2, 1234, 2000), 0,
                TimeSpan.FromMinutes(1));

            lines[5].Should().Contain("1,234 total").And.NotContain("1.234");
            progress.Should().Contain("(61.7%)").And.Contain("1,234.0 tracks/min");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Theory]
    [InlineData(nameof(PipelineStage.CreditDecomposition), "Stage 1A (credits)")]
    [InlineData(nameof(PipelineStage.AlbumCurators), "Stage 1B (albums)")]
    public void FormatStageProgress_CreditAndAlbumLines(string stageName, string label)
    {
        var snapshot = new StageTelemetrySnapshot(
            Requests: 3, Retries: 2, FailedBatches: 1, CompletedBatches: 3, TotalBatches: 10, ItemsResolved: 1234,
            ItemsTotal: 2000);

        var line = _formatter.FormatStageProgress(
            Enum.Parse<PipelineStage>(stageName), batchNumber: 3, snapshot, cachedCount: 56, TimeSpan.FromSeconds(90));

        // ETA = 90s / 3 * (10 - 3) = 210s.
        line.Should().Be($"{label} batch 3/10 | resolved 1,234 (cached 56) | retries 2 | failed 1 | elapsed 00:01:30 | ETA 00:03:30");
    }

    [Fact]
    public void FormatStageProgress_TrackLine_ShowsPercentAndThroughput()
    {
        var snapshot = new StageTelemetrySnapshot(2, 1, 0, 2, 4, 50, 200);

        var line = _formatter.FormatStageProgress(
            PipelineStage.TrackAssembly, batchNumber: 2, snapshot, cachedCount: 0, TimeSpan.FromMinutes(2));

        line.Should().Be(
            "Stage 1C (tracks) batch 2/4 | tracks 50/200 (25.0%) | 25.0 tracks/min | retries 1 | failed 0 | elapsed 00:02:00 | ETA 00:02:00");
    }

    [Fact]
    public void FormatStageProgress_TrackLine_ZeroEligible_PrintsZeroPercent()
    {
        var snapshot = new StageTelemetrySnapshot(0, 0, 0, 1, 1, 0, 0);

        var line = _formatter.FormatStageProgress(
            PipelineStage.TrackAssembly, batchNumber: 1, snapshot, cachedCount: 0, TimeSpan.FromSeconds(30));

        line.Should().Be(
            "Stage 1C (tracks) batch 1/1 | tracks 0/0 (0.0%) | 0.0 tracks/min | retries 0 | failed 0 | elapsed 00:00:30 | ETA 00:00:00");
    }

    [Fact]
    public void FormatStageProgress_TrackLine_ZeroElapsed_PrintsNotApplicableThroughput()
    {
        var snapshot = new StageTelemetrySnapshot(1, 0, 0, 1, 2, 10, 20);

        var line = _formatter.FormatStageProgress(
            PipelineStage.TrackAssembly, batchNumber: 1, snapshot, cachedCount: 0, TimeSpan.Zero);

        line.Should().Be(
            "Stage 1C (tracks) batch 1/2 | tracks 10/20 (50.0%) | n/a tracks/min | retries 0 | failed 0 | elapsed 00:00:00 | ETA 00:00:00");
    }

    [Fact]
    public void FormatStageProgress_BatchBeyondTotal_ClampsEtaToZero()
    {
        var snapshot = new StageTelemetrySnapshot(5, 0, 0, 5, 4, 5, 5);

        var line = _formatter.FormatStageProgress(
            PipelineStage.CreditDecomposition, batchNumber: 5, snapshot, cachedCount: 0, TimeSpan.FromSeconds(50));

        line.Should().EndWith("| elapsed 00:00:50 | ETA 00:00:00");
    }

    [Fact]
    public void FormatStageProgress_RejectsInvalidArguments()
    {
        var snapshot = new StageTelemetrySnapshot(0, 0, 0, 0, 1, 0, 0);

        ((Action)(() => _formatter.FormatStageProgress(PipelineStage.TrackAssembly, 0, snapshot, 0, TimeSpan.Zero)))
            .Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => _formatter.FormatStageProgress(PipelineStage.TrackAssembly, 1, null!, 0, TimeSpan.Zero)))
            .Should().Throw<ArgumentNullException>();
        ((Action)(() => _formatter.FormatStageProgress(PipelineStage.TrackAssembly, 1, snapshot, -1, TimeSpan.Zero)))
            .Should().Throw<ArgumentOutOfRangeException>();
        ((Action)(() => _formatter.FormatStageProgress(
                PipelineStage.TrackAssembly, 1, snapshot, 0, TimeSpan.FromSeconds(-1))))
            .Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(0L, "00:00:00")]
    [InlineData(59L, "00:00:59")]
    [InlineData(3_723L, "01:02:03")]
    [InlineData(90_061L, "25:01:01")]
    public void FormatDuration_UsesTotalHoursMinutesSeconds(long seconds, string expected)
    {
        ProgressFormatter.FormatDuration(TimeSpan.FromSeconds(seconds)).Should().Be(expected);
    }

    [Fact]
    public void FormatStageSkipped_SanitizesReason()
    {
        _formatter.FormatStageSkipped(PipelineStage.AlbumCurators, "run cancelled\u001b[31m by user\n")
            .Should().Be("Stage 1B (albums) skipped: run cancelled by user ");
    }

    [Fact]
    public void FormatStageSkipped_RejectsNullReason()
    {
        var act = () => _formatter.FormatStageSkipped(PipelineStage.AlbumCurators, null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void FormatPass2Summary_ProducesExactBlock()
    {
        _formatter.FormatPass2Summary(ReportSamples.Pass2()).Should().Equal(
            "Pass 2 Summary",
            "  Distinct artists before : 1,500",
            "  Merged variants         : 20",
            "  Renamed variants        : 7",
            "  Distinct artists after  : 1,480",
            "  Updated rows            : 3,210",
            "  Elapsed                 : 00:00:12");
    }

    [Theory]
    [InlineData(nameof(Pass2Status.DisabledByConfiguration), "Pass 2 skipped: disabled by configuration")]
    [InlineData(nameof(Pass2Status.SkippedCancelledByUser), "Pass 2 skipped: run cancelled by user")]
    [InlineData(nameof(Pass2Status.SkippedHaltedByCircuitBreaker), "Pass 2 skipped: run halted by circuit breaker")]
    [InlineData(nameof(Pass2Status.SkippedHaltedByFatalError), "Pass 2 skipped: run halted by fatal LLM error")]
    [InlineData(nameof(Pass2Status.SkippedIncompletePass1), "Pass 2 skipped: Pass 1 incomplete, pending tracks remain")]
    public void FormatPass2Skipped_HasDistinctReasonPerStatus(string statusName, string expected)
    {
        _formatter.FormatPass2Skipped(Enum.Parse<Pass2Status>(statusName)).Should().Be(expected);
    }

    [Fact]
    public void FormatPass2Skipped_CompletedStatus_Throws()
    {
        var act = () => _formatter.FormatPass2Skipped(Pass2Status.Completed);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void FormatPass2Skipped_UndefinedStatus_Throws()
    {
        var act = () => _formatter.FormatPass2Skipped((Pass2Status)99);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void FormatFinalReport_ProducesExactBlock()
    {
        var lines = _formatter.FormatFinalReport(ReportSamples.FinalReport(RunOutcome.Completed, Pass2Status.Completed));

        lines.Should().Equal(
            "Final Run Report",
            "  Outcome                 : Completed",
            "  Pass 2                  : completed",
            "  Tracks processed (run)  : 1,200",
            "  Total processed         : 5,000",
            "  Remaining pending       : 34",
            "  Orphaned pending        : 2",
            "  Total connections       : 12,345",
            "  Distinct artists        : 1,480",
            "  Total elapsed           : 01:02:03",
            "  Stage    | Requests | Retries | Failed batches",
            "  Stage 1A |       10 |       2 |              1",
            "  Stage 1B |        5 |       0 |              0",
            "  Stage 1C |       40 |       3 |              2",
            "  Total    |       55 |       5 |              3");
    }

    [Theory]
    [InlineData(nameof(RunOutcome.Completed), "Completed")]
    [InlineData(nameof(RunOutcome.CompletedWithErrors), "Completed with errors")]
    [InlineData(nameof(RunOutcome.HaltedByCircuitBreaker), "Halted by circuit breaker")]
    [InlineData(nameof(RunOutcome.HaltedByFatalError), "Halted by fatal LLM error")]
    [InlineData(nameof(RunOutcome.CancelledByUser), "Cancelled by user")]
    public void FormatFinalReport_DescribesEveryOutcome(string outcomeName, string expected)
    {
        var lines = _formatter.FormatFinalReport(
            ReportSamples.FinalReport(Enum.Parse<RunOutcome>(outcomeName), Pass2Status.Completed));

        lines[1].Should().Be($"  Outcome                 : {expected}");
    }

    [Theory]
    [InlineData(nameof(Pass2Status.Completed), "completed")]
    [InlineData(nameof(Pass2Status.DisabledByConfiguration), "skipped (disabled by configuration)")]
    [InlineData(nameof(Pass2Status.SkippedCancelledByUser), "skipped (run cancelled by user)")]
    [InlineData(nameof(Pass2Status.SkippedHaltedByCircuitBreaker), "skipped (run halted by circuit breaker)")]
    [InlineData(nameof(Pass2Status.SkippedHaltedByFatalError), "skipped (run halted by fatal LLM error)")]
    [InlineData(nameof(Pass2Status.SkippedIncompletePass1), "skipped (Pass 1 incomplete, pending tracks remain)")]
    public void FormatFinalReport_DescribesEveryPass2Status(string statusName, string expected)
    {
        var lines = _formatter.FormatFinalReport(
            ReportSamples.FinalReport(RunOutcome.Completed, Enum.Parse<Pass2Status>(statusName)));

        lines[2].Should().Be($"  Pass 2                  : {expected}");
    }

    [Fact]
    public void FormatFinalReport_UndefinedOutcome_Throws()
    {
        var act = () => _formatter.FormatFinalReport(ReportSamples.FinalReport((RunOutcome)99, Pass2Status.Completed));

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void FormatCircuitBreakerHeadline_IsSingleLine()
    {
        _formatter.FormatCircuitBreakerHeadline().Should().Be(
            "Run halted by circuit breaker: too many consecutive LLM batch failures. See the Final Run Report below.");
    }

    [Fact]
    public void FormatFatalErrorHeadline_IsSingleLine()
    {
        _formatter.FormatFatalErrorHeadline().Should().Be(
            "Run halted by fatal LLM error: non-transient provider rejection. See the Final Run Report below.");
    }

    [Fact]
    public void BlockFormatters_RejectNull()
    {
        ((Action)(() => _formatter.FormatStartupSummary(null!))).Should().Throw<ArgumentNullException>();
        ((Action)(() => _formatter.FormatPass2Summary(null!))).Should().Throw<ArgumentNullException>();
        ((Action)(() => _formatter.FormatFinalReport(null!))).Should().Throw<ArgumentNullException>();
    }
}
