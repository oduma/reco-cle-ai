using System.Collections.Concurrent;
using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Pipeline.Execution;
using ConCal.Pipeline.Planning;
using Microsoft.Extensions.Options;

namespace ConCal.Pipeline.Stages;

/// <summary>
/// Stage 1A: decomposes every uncached credit through the LLM in bounded-concurrency batches, persisting each
/// successful batch (with <see cref="CancellationToken.None"/>) before adding it to the shared in-memory cache.
/// </summary>
internal sealed class CreditDecompositionStage(
    IConCalLlmGateway gateway,
    IConnectionsStore store,
    IOptions<ConCalOptions> options,
    RunReportWriter writer)
{
    private const PipelineStage Stage = PipelineStage.CreditDecomposition;

    /// <param name="uncached">Credits missing from <paramref name="creditCache"/>.</param>
    /// <param name="creditCache">Cached decompositions; resolved credits are added once persisted.</param>
    /// <param name="state">The run's shared breaker and stage token.</param>
    /// <returns>The stage's telemetry (zero requests when skipped or when there is nothing to resolve).</returns>
    public async Task<StageTelemetry> RunAsync(
        IReadOnlyList<CreditWorkItem> uncached,
        ConcurrentDictionary<string, CreditDecomposition> creditCache,
        PipelineRunState state)
    {
        var llm = options.Value.Llm;
        var batches = Batcher.Partition(uncached, llm.CreditBatchSize);
        var telemetry = new StageTelemetry(batches.Count, uncached.Count);

        if (state.IsHalted)
        {
            writer.WriteStageSkipped(Stage, StageFailureMessages.HaltReason(state));
            return telemetry;
        }

        if (batches.Count == 0)
        {
            writer.WriteLine(ConCalLogLevel.Information, StageFailureMessages.NothingToResolve(Stage, creditCache.Count));
            return telemetry;
        }

        var tracker = writer.CreateStageTracker(Stage, telemetry, creditCache.Count);
        var runner = new StageBatchRunner(Stage, state, telemetry, tracker, writer, llm.MaxConsecutiveBatchFailures);

        await BoundedBatchDispatcher.RunAsync(
            batches,
            llm.MaxConcurrency,
            state.StageToken,
            (batch, batchNumber) => ProcessBatchAsync(batch, batchNumber, creditCache, runner)).ConfigureAwait(false);

        return telemetry;
    }

    private async Task ProcessBatchAsync(
        IReadOnlyList<CreditWorkItem> batch,
        int batchNumber,
        ConcurrentDictionary<string, CreditDecomposition> creditCache,
        StageBatchRunner runner)
    {
        List<CreditBatchItem> items = [.. batch.Select((work, id) => new CreditBatchItem(id, work.RawCredit))];
        var result = await runner.InvokeAsync(
            batchNumber,
            batch.Select(work => work.CreditKey),
            token => gateway.DecomposeCreditsAsync(items, token)).ConfigureAwait(false);
        if (result is null)
        {
            return;
        }

        var byId = StageBatchRunner.MapById(result.Items, item => item.Id);
        List<CreditDecomposition> resolved = [];
        List<string> omitted = [];
        for (var id = 0; id < batch.Count; id++)
        {
            var work = batch[id];
            if (byId.TryGetValue(id, out var item))
            {
                resolved.Add(new CreditDecomposition(work.CreditKey, work.RawCredit, item.PrimaryArtists, item.FeaturedArtists));
            }
            else
            {
                omitted.Add(work.CreditKey);
            }
        }

        runner.WarnOmitted(batchNumber, batch.Count, omitted);

        if (resolved.Count > 0)
        {
            await store.UpsertCreditDecompositionsAsync(resolved, CancellationToken.None).ConfigureAwait(false);
            foreach (var decomposition in resolved)
            {
                creditCache[decomposition.CreditKey] = decomposition;
            }
        }

        runner.CompleteSuccess(result.RetryCount, resolved.Count);
    }
}
