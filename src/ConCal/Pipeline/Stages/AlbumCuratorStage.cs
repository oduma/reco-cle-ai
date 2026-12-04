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
/// Stage 1B: extracts curators for every uncached album through the LLM in bounded-concurrency batches, persisting
/// each successful batch (with <see cref="CancellationToken.None"/>) before adding it to the shared in-memory cache.
/// </summary>
internal sealed class AlbumCuratorStage(
    IConCalLlmGateway gateway,
    IConnectionsStore store,
    IOptions<ConCalOptions> options,
    RunReportWriter writer)
{
    private const PipelineStage Stage = PipelineStage.AlbumCurators;

    /// <param name="uncached">Albums missing from <paramref name="albumCache"/>.</param>
    /// <param name="albumCache">Cached curator results; resolved albums are added once persisted.</param>
    /// <param name="state">The run's shared breaker and stage token.</param>
    /// <returns>The stage's telemetry (zero requests when skipped or when there is nothing to resolve).</returns>
    public async Task<StageTelemetry> RunAsync(
        IReadOnlyList<AlbumWorkItem> uncached,
        ConcurrentDictionary<string, AlbumCuratorResult> albumCache,
        PipelineRunState state)
    {
        var llm = options.Value.Llm;
        var batches = Batcher.Partition(uncached, llm.AlbumBatchSize);
        var telemetry = new StageTelemetry(batches.Count, uncached.Count);

        if (state.IsHalted)
        {
            writer.WriteStageSkipped(Stage, StageFailureMessages.HaltReason(state));
            return telemetry;
        }

        if (batches.Count == 0)
        {
            writer.WriteLine(ConCalLogLevel.Information, StageFailureMessages.NothingToResolve(Stage, albumCache.Count));
            return telemetry;
        }

        var tracker = writer.CreateStageTracker(Stage, telemetry, albumCache.Count);
        var runner = new StageBatchRunner(Stage, state, telemetry, tracker, writer, llm.MaxConsecutiveBatchFailures);

        await BoundedBatchDispatcher.RunAsync(
            batches,
            llm.MaxConcurrency,
            state.StageToken,
            (batch, batchNumber) => ProcessBatchAsync(batch, batchNumber, albumCache, runner)).ConfigureAwait(false);

        return telemetry;
    }

    private async Task ProcessBatchAsync(
        IReadOnlyList<AlbumWorkItem> batch,
        int batchNumber,
        ConcurrentDictionary<string, AlbumCuratorResult> albumCache,
        StageBatchRunner runner)
    {
        List<AlbumBatchItem> items = [.. batch.Select((work, id) => new AlbumBatchItem(id, work.RawAlbum))];
        var result = await runner.InvokeAsync(
            batchNumber,
            batch.Select(work => work.AlbumKey),
            token => gateway.ExtractAlbumCuratorsAsync(items, token)).ConfigureAwait(false);
        if (result is null)
        {
            return;
        }

        var byId = StageBatchRunner.MapById(result.Items, item => item.Id);
        List<AlbumCuratorResult> resolved = [];
        List<string> omitted = [];
        for (var id = 0; id < batch.Count; id++)
        {
            var work = batch[id];
            if (byId.TryGetValue(id, out var item))
            {
                resolved.Add(new AlbumCuratorResult(work.AlbumKey, work.RawAlbum, item.Curators));
            }
            else
            {
                omitted.Add(work.AlbumKey);
            }
        }

        runner.WarnOmitted(batchNumber, batch.Count, omitted);

        if (resolved.Count > 0)
        {
            await store.UpsertAlbumCuratorsAsync(resolved, CancellationToken.None).ConfigureAwait(false);
            foreach (var curators in resolved)
            {
                albumCache[curators.AlbumKey] = curators;
            }
        }

        runner.CompleteSuccess(result.RetryCount, resolved.Count);
    }
}
