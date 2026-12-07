using ConCal.Abstractions;
using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Pipeline.Execution;

namespace ConCal.Pipeline.Stages;

/// <summary>
/// The per-batch mechanics shared by Stages 1A, 1B and 1C: invoke the gateway on the stage token, classify the
/// outcome (success, user/breaker cancellation, <see cref="LlmBatchException"/>), feed the circuit breaker (or halt the
/// run immediately on a fatal HTTP 401/403/404) and
/// record each completed batch in <see cref="StageTelemetry"/> before notifying the <see cref="StageProgressTracker"/>.
/// One instance serves one stage run.
/// </summary>
internal sealed class StageBatchRunner(
    PipelineStage stage,
    PipelineRunState state,
    StageTelemetry telemetry,
    StageProgressTracker tracker,
    RunReportWriter writer,
    int maxConsecutiveFailures)
{
    /// <summary>
    /// Calls the gateway. Returns the result on success (after resetting the breaker), or <see langword="null"/> when
    /// the batch failed (already counted, logged and reported complete) or was cancelled through the stage token
    /// (silently dropped: not counted, not logged). An <see cref="OperationCanceledException"/> raised while the
    /// stage token is not cancelled is unexpected and propagates.
    /// </summary>
    public async Task<LlmBatchResult<TItem>?> InvokeAsync<TItem>(
        int batchNumber,
        IEnumerable<string> affectedKeys,
        Func<CancellationToken, Task<LlmBatchResult<TItem>>> call)
    {
        LlmBatchResult<TItem> result;
        try
        {
            result = await call(state.StageToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (state.StageToken.IsCancellationRequested)
        {
            return null;
        }
        catch (LlmBatchException ex)
        {
            telemetry.RecordFailure(ex.RetryCount);
            writer.WriteLine(
                ConCalLogLevel.Error,
                StageFailureMessages.BatchFailed(stage, batchNumber, telemetry.TotalBatches, ex, affectedKeys));
            if (StageFailureMessages.IsFatalStatus(ex.HttpStatusCode))
            {
                if (state.RecordFatalBatchFailure())
                {
                    writer.WriteLine(ConCalLogLevel.Critical, StageFailureMessages.FatalErrorHalted(ex.HttpStatusCode!.Value));
                }
            }
            else if (state.RecordBatchFailure())
            {
                writer.WriteLine(
                    ConCalLogLevel.Critical,
                    StageFailureMessages.CircuitBreakerTripped(state.ConsecutiveFailures, maxConsecutiveFailures));
            }

            tracker.OnBatchCompleted();
            return null;
        }

        state.RecordBatchSuccess();
        return result;
    }

    /// <summary>Writes one sanitized <c>Warning</c> listing the batch's items the LLM returned no result for.</summary>
    public void WarnOmitted(int batchNumber, int batchSize, IReadOnlyCollection<string> omittedKeys)
    {
        if (omittedKeys.Count == 0)
        {
            return;
        }

        writer.WriteLine(
            ConCalLogLevel.Warning,
            StageFailureMessages.ResultsOmitted(stage, batchNumber, telemetry.TotalBatches, batchSize, omittedKeys));
    }

    /// <summary>Completes a successful LLM batch (call after its results are persisted).</summary>
    public void CompleteSuccess(int retryCount, int itemsResolved)
    {
        telemetry.RecordSuccess(retryCount, itemsResolved);
        tracker.OnBatchCompleted();
    }

    /// <summary>Completes a Stage 1C batch that needed no LLM call (call after its commit).</summary>
    public void CompleteWithoutLlm(int itemsResolved)
    {
        telemetry.RecordNoLlmBatch(itemsResolved);
        tracker.OnBatchCompleted();
    }

    /// <summary>Correlates result items by <c>Id</c> (CN-2): the first item for an <c>Id</c> wins.</summary>
    public static Dictionary<int, TItem> MapById<TItem>(IEnumerable<TItem> items, Func<TItem, int> id)
    {
        var map = new Dictionary<int, TItem>();
        foreach (var item in items)
        {
            map.TryAdd(id(item), item);
        }

        return map;
    }
}
