using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Tests.Llm.TestSupport;
using ConCal.Tests.Observability.Reports;
using ConCal.Tests.Observability.TestSupport;

namespace ConCal.Tests.Observability;

public sealed class RunReportWriterTests
{
    private readonly ManualTimeProvider _time = new();
    private readonly RecordingReporter _reporter = new();
    private readonly ProgressFormatter _formatter = new();

    [Fact]
    public void WriteStartupSummary_WritesEachLineAtInformation()
    {
        CreateWriter().WriteStartupSummary(ReportSamples.Startup());

        _reporter.Entries.Should().OnlyContain(e => e.Level == ConCalLogLevel.Information);
        _reporter.Messages.Should().Equal(_formatter.FormatStartupSummary(ReportSamples.Startup()));
    }

    [Fact]
    public void CreateStageTracker_UsesConfiguredCadenceTimeAndCachedCount()
    {
        var telemetry = new StageTelemetry(totalBatches: 3, itemsTotal: 3);
        var tracker = CreateWriter(everyN: 2).CreateStageTracker(PipelineStage.AlbumCurators, telemetry, cachedCount: 9);

        for (var i = 0; i < 3; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(10));
            telemetry.RecordSuccess(retryCount: 0, itemsResolved: 1);
            tracker.OnBatchCompleted();
        }

        tracker.Stage.Should().Be(PipelineStage.AlbumCurators);
        _reporter.Messages.Should().Equal(
            "Stage 1B (albums) batch 2/3 | resolved 2 (cached 9) | retries 0 | failed 0 | elapsed 00:00:20 | ETA 00:00:10",
            "Stage 1B (albums) batch 3/3 | resolved 3 (cached 9) | retries 0 | failed 0 | elapsed 00:00:30 | ETA 00:00:00");
    }

    [Fact]
    public void WriteStageSkipped_WritesInformationLine()
    {
        CreateWriter().WriteStageSkipped(PipelineStage.TrackAssembly, "run cancelled by user");

        _reporter.Entries.Should().Equal((ConCalLogLevel.Information, "Stage 1C (tracks) skipped: run cancelled by user"));
    }

    [Fact]
    public void WritePass2Summary_WritesBlockAtInformation()
    {
        CreateWriter().WritePass2Summary(ReportSamples.Pass2());

        _reporter.Entries.Should().OnlyContain(e => e.Level == ConCalLogLevel.Information);
        _reporter.Messages.Should().Equal(_formatter.FormatPass2Summary(ReportSamples.Pass2()));
    }

    [Fact]
    public void WritePass2Skipped_WritesReasonAtInformation()
    {
        CreateWriter().WritePass2Skipped(Pass2Status.DisabledByConfiguration);

        _reporter.Entries.Should().Equal((ConCalLogLevel.Information, "Pass 2 skipped: disabled by configuration"));
    }

    [Theory]
    [InlineData(nameof(RunOutcome.Completed))]
    [InlineData(nameof(RunOutcome.CompletedWithErrors))]
    [InlineData(nameof(RunOutcome.CancelledByUser))]
    public void WriteFinalReport_NonHaltedOutcome_WritesOnlyInformation(string outcomeName)
    {
        var report = ReportSamples.FinalReport(Enum.Parse<RunOutcome>(outcomeName), Pass2Status.Completed);

        CreateWriter().WriteFinalReport(report);

        _reporter.Entries.Should().OnlyContain(e => e.Level == ConCalLogLevel.Information);
        _reporter.Messages.Should().Equal(_formatter.FormatFinalReport(report));
    }

    [Fact]
    public void WriteFinalReport_HaltedByCircuitBreaker_WritesErrorHeadlineFirst()
    {
        var report = ReportSamples.FinalReport(RunOutcome.HaltedByCircuitBreaker, Pass2Status.SkippedHaltedByCircuitBreaker);

        CreateWriter().WriteFinalReport(report);

        var entries = _reporter.Entries;
        entries[0].Should().Be((ConCalLogLevel.Error, _formatter.FormatCircuitBreakerHeadline()));
        entries.Skip(1).Should().OnlyContain(e => e.Level == ConCalLogLevel.Information);
        entries.Skip(1).Select(e => e.Message).Should().Equal(_formatter.FormatFinalReport(report));
    }

    [Fact]
    public void WriteFinalReport_HaltedByFatalError_WritesFatalHeadlineFirst()
    {
        var report = ReportSamples.FinalReport(RunOutcome.HaltedByFatalError, Pass2Status.SkippedHaltedByFatalError);

        CreateWriter().WriteFinalReport(report);

        var entries = _reporter.Entries;
        entries[0].Should().Be((ConCalLogLevel.Error,
            "Run halted by fatal LLM error: non-transient provider rejection. See the Final Run Report below."));
        entries.Skip(1).Should().OnlyContain(e => e.Level == ConCalLogLevel.Information);
        entries.Skip(1).Select(e => e.Message).Should().Equal(_formatter.FormatFinalReport(report));
        entries.Skip(1).Select(e => e.Message).Should().Contain("  Outcome                 : Halted by fatal LLM error")
            .And.Contain("  Pass 2                  : skipped (run halted by fatal LLM error)");
    }

    [Fact]
    public void WriteLine_PassesThroughToReporter()
    {
        CreateWriter().WriteLine(ConCalLogLevel.Warning, "careful");

        _reporter.Entries.Should().Equal((ConCalLogLevel.Warning, "careful"));
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        ((Action)(() => _ = new RunReportWriter(null!, _formatter, _time, 1))).Should().Throw<ArgumentNullException>();
        ((Action)(() => _ = new RunReportWriter(_reporter, null!, _time, 1))).Should().Throw<ArgumentNullException>();
        ((Action)(() => _ = new RunReportWriter(_reporter, _formatter, null!, 1))).Should().Throw<ArgumentNullException>();
        ((Action)(() => _ = new RunReportWriter(_reporter, _formatter, _time, 0))).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void WriteMethods_RejectNull()
    {
        var writer = CreateWriter();

        ((Action)(() => writer.WriteStartupSummary(null!))).Should().Throw<ArgumentNullException>();
        ((Action)(() => writer.WritePass2Summary(null!))).Should().Throw<ArgumentNullException>();
        ((Action)(() => writer.WriteFinalReport(null!))).Should().Throw<ArgumentNullException>();
        ((Action)(() => writer.WriteLine(ConCalLogLevel.Information, null!))).Should().Throw<ArgumentNullException>();
        _reporter.Entries.Should().BeEmpty();
    }

    private RunReportWriter CreateWriter(int everyN = 1) => new(_reporter, _formatter, _time, everyN);
}
