namespace ConCal.Pipeline.Execution;

/// <summary>
/// Runs batches with bounded concurrency. Cancellation of the stage token stops new batches from starting
/// but never abandons batches already in flight: they always finish before <see cref="RunAsync{T}"/> returns.
/// </summary>
internal static class BoundedBatchDispatcher
{
    /// <param name="processBatch">Invoked with the batch and its 1-based number, in start order.</param>
    /// <remarks>
    /// Cancellation returns normally. Any exception thrown by <paramref name="processBatch"/> propagates once all
    /// started batches have finished; the first one is rethrown.
    /// </remarks>
    public static async Task RunAsync<T>(
        IReadOnlyList<T> batches,
        int maxConcurrency,
        CancellationToken stageToken,
        Func<T, int, Task> processBatch)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConcurrency, 1);

        using var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
        var started = new List<Task>(batches.Count);

        for (var i = 0; i < batches.Count; i++)
        {
            if (stageToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await semaphore.WaitAsync(stageToken).ConfigureAwait(false);

                // SemaphoreSlim can grant a slot released concurrently with the token's cancellation; never start a
                // batch after cancellation (the slot is not returned: the loop ends and the semaphore is disposed).
                stageToken.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                break;
            }

            started.Add(RunOneAsync(semaphore, batches[i], i + 1, processBatch));
        }

        await Task.WhenAll(started).ConfigureAwait(false);
    }

    private static async Task RunOneAsync<T>(
        SemaphoreSlim semaphore, T batch, int batchNumber, Func<T, int, Task> processBatch)
    {
        try
        {
            await processBatch(batch, batchNumber).ConfigureAwait(false);
        }
        finally
        {
            semaphore.Release();
        }
    }
}
