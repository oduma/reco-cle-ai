using ConCal.Observability.Reports;

namespace ConCal.Observability;

/// <summary>
/// Reports one stage's progress every <c>N</c> completed batches and on the final batch. Create one
/// tracker when the stage starts (it captures its start timestamp then). Callers record the batch in
/// <see cref="StageTelemetry"/> first and then call <see cref="OnBatchCompleted"/> exactly once per batch.
/// </summary>
internal sealed class StageProgressTracker
{
    private readonly Lock _gate = new();
    private readonly StageTelemetry _telemetry;
    private readonly TimeProvider _time;
    private readonly int _reportEveryNBatches;
    private readonly IConCalReporter _reporter;
    private readonly ProgressFormatter _formatter;
    private readonly int _cachedCount;
    private readonly long _startTimestamp;
    private int _batchesSeen;

    public StageProgressTracker(
        PipelineStage stage,
        StageTelemetry telemetry,
        TimeProvider time,
        int reportEveryNBatches,
        IConCalReporter reporter,
        ProgressFormatter formatter,
        int cachedCount = 0)
    {
        ArgumentNullException.ThrowIfNull(telemetry);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(reportEveryNBatches);
        ArgumentNullException.ThrowIfNull(reporter);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentOutOfRangeException.ThrowIfNegative(cachedCount);

        Stage = stage;
        _telemetry = telemetry;
        _time = time;
        _reportEveryNBatches = reportEveryNBatches;
        _reporter = reporter;
        _formatter = formatter;
        _cachedCount = cachedCount;
        _startTimestamp = time.GetTimestamp();
    }

    public PipelineStage Stage { get; }

    public TimeSpan Elapsed => _time.GetElapsedTime(_startTimestamp);

    /// <summary>
    /// Counts the batch under a lock (so concurrent callers each get a distinct batch number and no
    /// number prints twice) and reports when it is a multiple of N or the stage's last batch.
    /// </summary>
    public void OnBatchCompleted()
    {
        lock (_gate)
        {
            var batchNumber = ++_batchesSeen;
            var snapshot = _telemetry.Snapshot();
            if (batchNumber % _reportEveryNBatches != 0 && batchNumber != snapshot.TotalBatches)
            {
                return;
            }

            _reporter.Write(
                ConCalLogLevel.Information,
                _formatter.FormatStageProgress(Stage, batchNumber, snapshot, _cachedCount, Elapsed));
        }
    }
}
