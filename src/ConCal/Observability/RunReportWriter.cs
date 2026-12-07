using ConCal.Observability.Reports;

namespace ConCal.Observability;

/// <summary>Façade the pipeline uses to emit every PRD §6.2 report through <see cref="IConCalReporter"/>.</summary>
internal sealed class RunReportWriter
{
    private readonly IConCalReporter _reporter;
    private readonly ProgressFormatter _formatter;
    private readonly TimeProvider _time;
    private readonly int _reportEveryNBatches;

    public RunReportWriter(IConCalReporter reporter, ProgressFormatter formatter, TimeProvider time, int reportEveryNBatches)
    {
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(reportEveryNBatches);

        _reporter = reporter;
        _formatter = formatter;
        _time = time;
        _reportEveryNBatches = reportEveryNBatches;
    }

    /// <summary>Writes an already-composed (and, for untrusted fragments, already-sanitized) line.</summary>
    public void WriteLine(ConCalLogLevel level, string message)
    {
        ArgumentNullException.ThrowIfNull(message);

        _reporter.Write(level, message);
    }

    public void WriteStartupSummary(StartupSummary summary) => WriteBlock(_formatter.FormatStartupSummary(summary));

    /// <summary>Starts a stage's progress clock; call when the stage begins.</summary>
    public StageProgressTracker CreateStageTracker(PipelineStage stage, StageTelemetry telemetry, int cachedCount) =>
        new(stage, telemetry, _time, _reportEveryNBatches, _reporter, _formatter, cachedCount);

    public void WriteStageSkipped(PipelineStage stage, string reason) =>
        _reporter.Write(ConCalLogLevel.Information, _formatter.FormatStageSkipped(stage, reason));

    public void WritePass2Summary(Pass2Summary summary) => WriteBlock(_formatter.FormatPass2Summary(summary));

    public void WritePass2Skipped(Pass2Status status) =>
        _reporter.Write(ConCalLogLevel.Information, _formatter.FormatPass2Skipped(status));

    /// <summary>
    /// Writes the Final Run Report, preceded by an <c>Error</c> headline when the circuit breaker or a fatal LLM error
    /// halted the run.
    /// </summary>
    public void WriteFinalReport(FinalRunReport report)
    {
        var lines = _formatter.FormatFinalReport(report);
        var headline = report.Outcome switch
        {
            RunOutcome.HaltedByCircuitBreaker => _formatter.FormatCircuitBreakerHeadline(),
            RunOutcome.HaltedByFatalError => _formatter.FormatFatalErrorHeadline(),
            _ => null,
        };
        if (headline is not null)
        {
            _reporter.Write(ConCalLogLevel.Error, headline);
        }

        WriteBlock(lines);
    }

    private void WriteBlock(IReadOnlyList<string> lines)
    {
        foreach (var line in lines)
        {
            _reporter.Write(ConCalLogLevel.Information, line);
        }
    }
}
