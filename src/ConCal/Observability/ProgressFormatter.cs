using System.Globalization;
using ConCal.Observability.Reports;

namespace ConCal.Observability;

/// <summary>
/// Pure text builders for every PRD §6.2 report. Numbers use invariant <c>N0</c>, percentages and
/// throughput one decimal, durations total-hours <c>hh:mm:ss</c>. Multi-line blocks are returned as
/// separate lines so each one is written (and level-tagged) on its own.
/// </summary>
internal sealed class ProgressFormatter
{
    private const string NotApplicable = "n/a";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    /// <summary>Formats as <c>hh:mm:ss</c>, with hours counting past 24 instead of wrapping into days.</summary>
    public static string FormatDuration(TimeSpan duration) =>
        string.Create(Invariant, $"{(long)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}");

    public IReadOnlyList<string> FormatStartupSummary(StartupSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var configFiles = summary.LoadedConfigFiles.Count == 0
            ? "(none)"
            : string.Join(", ", summary.LoadedConfigFiles.Select(file => ConsoleTextSanitizer.Sanitize(file)));

        return
        [
            "Startup Summary",
            $"  Config files loaded : {configFiles}",
            $"  Clementine DB       : {ConsoleTextSanitizer.Sanitize(summary.ClementineDbPath)}",
            $"  Output DB           : {ConsoleTextSanitizer.Sanitize(summary.OutputDbPath)}",
            $"  Model               : {ConsoleTextSanitizer.Sanitize(summary.Model)}",
            string.Create(Invariant,
                $"  Library songs       : {summary.TotalLibrarySongs:N0} total | {summary.AlreadyProcessed:N0} processed | {summary.Pending:N0} pending | {summary.OrphanedPending:N0} orphaned pending"),
            string.Create(Invariant,
                $"  Unique credits      : {summary.CachedCredits:N0} cached | {summary.UncachedCredits:N0} uncached"),
            string.Create(Invariant,
                $"  Unique albums       : {summary.CachedAlbums:N0} cached | {summary.UncachedAlbums:N0} uncached"),
        ];
    }

    /// <summary>
    /// One progress line for batch <paramref name="batchNumber"/>. ETA is
    /// <c>elapsed / batchNumber * (total - batchNumber)</c>; Stage 1C adds the eligible-track percentage
    /// and the stage's running tracks/min (<c>n/a</c> while no time has elapsed).
    /// </summary>
    public string FormatStageProgress(
        PipelineStage stage, int batchNumber, StageTelemetrySnapshot snapshot, int cachedCount, TimeSpan elapsed)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchNumber);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentOutOfRangeException.ThrowIfNegative(cachedCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(elapsed, TimeSpan.Zero);

        var remainingBatches = Math.Max(0, snapshot.TotalBatches - batchNumber);
        var eta = TimeSpan.FromTicks(elapsed.Ticks / batchNumber * remainingBatches);
        var head = string.Create(Invariant, $"{stage.DisplayName()} batch {batchNumber:N0}/{snapshot.TotalBatches:N0}");
        var tail = string.Create(Invariant,
            $"retries {snapshot.Retries:N0} | failed {snapshot.FailedBatches:N0} | elapsed {FormatDuration(elapsed)} | ETA {FormatDuration(eta)}");

        if (stage != PipelineStage.TrackAssembly)
        {
            return string.Create(Invariant,
                $"{head} | resolved {snapshot.ItemsResolved:N0} (cached {cachedCount:N0}) | {tail}");
        }

        var percent = snapshot.ItemsTotal == 0 ? 0d : snapshot.ItemsResolved * 100d / snapshot.ItemsTotal;
        var throughput = elapsed == TimeSpan.Zero
            ? NotApplicable
            : (snapshot.ItemsResolved / elapsed.TotalMinutes).ToString("N1", Invariant);

        return string.Create(Invariant,
            $"{head} | tracks {snapshot.ItemsResolved:N0}/{snapshot.ItemsTotal:N0} ({percent:F1}%) | {throughput} tracks/min | {tail}");
    }

    public string FormatStageSkipped(PipelineStage stage, string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);

        return $"{stage.DisplayName()} skipped: {ConsoleTextSanitizer.Sanitize(reason)}";
    }

    public IReadOnlyList<string> FormatPass2Summary(Pass2Summary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        return
        [
            "Pass 2 Summary",
            string.Create(Invariant, $"  Distinct artists before : {summary.DistinctBefore:N0}"),
            string.Create(Invariant, $"  Merged variants         : {summary.MergedVariants:N0}"),
            string.Create(Invariant, $"  Renamed variants        : {summary.RenamedVariants:N0}"),
            string.Create(Invariant, $"  Distinct artists after  : {summary.DistinctAfter:N0}"),
            string.Create(Invariant, $"  Updated rows            : {summary.UpdatedRows:N0}"),
            $"  Elapsed                 : {FormatDuration(summary.Elapsed)}",
        ];
    }

    /// <exception cref="ArgumentException"><paramref name="status"/> is <see cref="Pass2Status.Completed"/>.</exception>
    public string FormatPass2Skipped(Pass2Status status) =>
        SkipReason(status) is { } reason
            ? $"Pass 2 skipped: {reason}"
            : throw new ArgumentException("Pass 2 completed; it was not skipped.", nameof(status));

    public string FormatCircuitBreakerHeadline() =>
        "Run halted by circuit breaker: too many consecutive LLM batch failures. See the Final Run Report below.";

    public string FormatFatalErrorHeadline() =>
        "Run halted by fatal LLM error: non-transient provider rejection. See the Final Run Report below.";

    public IReadOnlyList<string> FormatFinalReport(FinalRunReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var pass2 = SkipReason(report.Pass2) is { } reason ? $"skipped ({reason})" : "completed";

        return
        [
            "Final Run Report",
            $"  Outcome                 : {DescribeOutcome(report.Outcome)}",
            $"  Pass 2                  : {pass2}",
            string.Create(Invariant, $"  Tracks processed (run)  : {report.TracksProcessedThisRun:N0}"),
            string.Create(Invariant, $"  Total processed         : {report.TotalProcessed:N0}"),
            string.Create(Invariant, $"  Remaining pending       : {report.RemainingPending:N0}"),
            string.Create(Invariant, $"  Orphaned pending        : {report.OrphanedPending:N0}"),
            string.Create(Invariant, $"  Total connections       : {report.TotalConnections:N0}"),
            string.Create(Invariant, $"  Distinct artists        : {report.DistinctArtists:N0}"),
            $"  Total elapsed           : {FormatDuration(report.TotalElapsed)}",
            "  Stage    | Requests | Retries | Failed batches",
            StageRow("Stage 1A", report.CreditStage.Requests, report.CreditStage.Retries, report.CreditStage.FailedBatches),
            StageRow("Stage 1B", report.AlbumStage.Requests, report.AlbumStage.Retries, report.AlbumStage.FailedBatches),
            StageRow("Stage 1C", report.TrackStage.Requests, report.TrackStage.Retries, report.TrackStage.FailedBatches),
            StageRow("Total", report.TotalRequests, report.TotalRetries, report.TotalFailedBatches),
        ];
    }

    private static string StageRow(string label, int requests, int retries, int failedBatches) =>
        string.Create(Invariant, $"  {label,-8} | {requests,8:N0} | {retries,7:N0} | {failedBatches,14:N0}");

    /// <summary>Human reason a status skipped Pass 2, or <see langword="null"/> when Pass 2 completed.</summary>
    private static string? SkipReason(Pass2Status status) => status switch
    {
        Pass2Status.Completed => null,
        Pass2Status.DisabledByConfiguration => "disabled by configuration",
        Pass2Status.SkippedCancelledByUser => "run cancelled by user",
        Pass2Status.SkippedHaltedByCircuitBreaker => "run halted by circuit breaker",
        Pass2Status.SkippedIncompletePass1 => "Pass 1 incomplete, pending tracks remain",
        Pass2Status.SkippedHaltedByFatalError => "run halted by fatal LLM error",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Undefined Pass 2 status."),
    };

    private static string DescribeOutcome(RunOutcome outcome) => outcome switch
    {
        RunOutcome.Completed => "Completed",
        RunOutcome.CompletedWithErrors => "Completed with errors",
        RunOutcome.HaltedByCircuitBreaker => "Halted by circuit breaker",
        RunOutcome.CancelledByUser => "Cancelled by user",
        RunOutcome.HaltedByFatalError => "Halted by fatal LLM error",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Undefined run outcome."),
    };
}
