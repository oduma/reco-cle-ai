namespace ConCal.Observability.Reports;

/// <summary>
/// Lock-free (<see cref="Interlocked"/>) per-stage counters shared by concurrent batch workers. Every
/// record call counts one completed batch; a failed batch still counts its request and retries.
/// </summary>
internal sealed class StageTelemetry
{
    private int _requests;
    private int _retries;
    private int _failedBatches;
    private int _completedBatches;
    private int _itemsResolved;

    public StageTelemetry(int totalBatches, int itemsTotal)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalBatches);
        ArgumentOutOfRangeException.ThrowIfNegative(itemsTotal);

        TotalBatches = totalBatches;
        ItemsTotal = itemsTotal;
    }

    public int Requests => Volatile.Read(ref _requests);

    public int Retries => Volatile.Read(ref _retries);

    public int FailedBatches => Volatile.Read(ref _failedBatches);

    public int CompletedBatches => Volatile.Read(ref _completedBatches);

    public int ItemsResolved => Volatile.Read(ref _itemsResolved);

    public int TotalBatches { get; }

    public int ItemsTotal { get; }

    /// <summary>An LLM batch succeeded and resolved <paramref name="itemsResolved"/> items.</summary>
    public void RecordSuccess(int retryCount, int itemsResolved)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(retryCount);
        ArgumentOutOfRangeException.ThrowIfNegative(itemsResolved);

        Interlocked.Increment(ref _requests);
        Interlocked.Add(ref _retries, retryCount);
        Interlocked.Add(ref _itemsResolved, itemsResolved);
        Interlocked.Increment(ref _completedBatches);
    }

    /// <summary>An LLM batch failed after <paramref name="retryCount"/> retries; nothing was resolved.</summary>
    public void RecordFailure(int retryCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(retryCount);

        Interlocked.Increment(ref _requests);
        Interlocked.Add(ref _retries, retryCount);
        Interlocked.Increment(ref _failedBatches);
        Interlocked.Increment(ref _completedBatches);
    }

    /// <summary>A Stage 1C batch with no titles: counts the batch, not a request.</summary>
    public void RecordNoLlmBatch(int itemsResolved)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(itemsResolved);

        Interlocked.Add(ref _itemsResolved, itemsResolved);
        Interlocked.Increment(ref _completedBatches);
    }

    public StageTelemetrySnapshot Snapshot() =>
        new(Requests, Retries, FailedBatches, CompletedBatches, TotalBatches, ItemsResolved, ItemsTotal);
}
