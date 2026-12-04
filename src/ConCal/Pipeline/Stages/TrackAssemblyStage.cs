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
/// Stage 1C: extracts title artists for the titled songs of each batch, assembles every ready song's six-tier
/// connections and commits the batch in one atomic transaction (with <see cref="CancellationToken.None"/>).
/// A batch without titles makes no LLM call and never touches the circuit breaker.
/// </summary>
internal sealed class TrackAssemblyStage(
    IConCalLlmGateway gateway,
    IConnectionsStore store,
    IOptions<ConCalOptions> options,
    RunReportWriter writer)
{
    private const PipelineStage Stage = PipelineStage.TrackAssembly;

    /// <param name="eligible">Pending songs whose credits and album are all cached (see <see cref="UpstreamDependencyGuard"/>).</param>
    /// <param name="creditCache">Credit decompositions covering every eligible song's credits.</param>
    /// <param name="albumCache">Album curator results covering every eligible song's album.</param>
    /// <param name="state">The run's shared breaker and stage token.</param>
    public async Task<TrackStageResult> RunAsync(
        IReadOnlyList<ClementineSong> eligible,
        IReadOnlyDictionary<string, CreditDecomposition> creditCache,
        IReadOnlyDictionary<string, AlbumCuratorResult> albumCache,
        PipelineRunState state)
    {
        var config = options.Value;
        var batches = Batcher.Partition(eligible, config.Llm.TrackBatchSize);
        var telemetry = new StageTelemetry(batches.Count, eligible.Count);

        if (state.IsHalted)
        {
            writer.WriteStageSkipped(Stage, StageFailureMessages.HaltReason(state));
            return new TrackStageResult(0, 0, telemetry);
        }

        if (batches.Count == 0)
        {
            writer.WriteLine(ConCalLogLevel.Information, StageFailureMessages.NoEligibleTracks);
            return new TrackStageResult(0, 0, telemetry);
        }

        var tracker = writer.CreateStageTracker(Stage, telemetry, cachedCount: 0);
        var runner = new StageBatchRunner(Stage, state, telemetry, tracker, writer, config.Llm.MaxConsecutiveBatchFailures);
        var unresolvedTitles = 0;

        await BoundedBatchDispatcher.RunAsync(
            batches,
            config.Llm.MaxConcurrency,
            state.StageToken,
            async (batch, batchNumber) =>
            {
                var unresolved = await ProcessBatchAsync(batch, batchNumber, creditCache, albumCache, config, runner)
                    .ConfigureAwait(false);
                Interlocked.Add(ref unresolvedTitles, unresolved);
            }).ConfigureAwait(false);

        return new TrackStageResult(telemetry.ItemsResolved, unresolvedTitles, telemetry);
    }

    /// <returns>The number of titled songs excluded because their Id was omitted from the LLM result.</returns>
    private async Task<int> ProcessBatchAsync(
        IReadOnlyList<ClementineSong> batch,
        int batchNumber,
        IReadOnlyDictionary<string, CreditDecomposition> creditCache,
        IReadOnlyDictionary<string, AlbumCuratorResult> albumCache,
        ConCalOptions config,
        StageBatchRunner runner)
    {
        List<TitleBatchItem> titleItems = [];
        foreach (var song in batch)
        {
            if (HasTitle(song))
            {
                titleItems.Add(new TitleBatchItem(titleItems.Count, MainArtists(song, creditCache), song.Title.Trim()));
            }
        }

        IReadOnlyDictionary<int, TitleBatchResultItem> titlesById = new Dictionary<int, TitleBatchResultItem>();
        var retryCount = 0;
        if (titleItems.Count > 0)
        {
            var result = await runner.InvokeAsync(
                batchNumber,
                batch.Select(song => song.Filename),
                token => gateway.ExtractTitleArtistsAsync(titleItems, token)).ConfigureAwait(false);
            if (result is null)
            {
                return 0;
            }

            titlesById = StageBatchRunner.MapById(result.Items, item => item.Id);
            retryCount = result.RetryCount;
        }

        List<string> readyFilenames = [];
        List<SongArtistConnection> connections = [];
        List<string> unresolved = [];
        var titleId = 0;
        foreach (var song in batch)
        {
            TitleExtractionResult? title = null;
            if (HasTitle(song))
            {
                if (!titlesById.TryGetValue(titleId++, out var extracted))
                {
                    unresolved.Add(song.Filename);
                    continue;
                }

                title = new TitleExtractionResult(extracted.FeaturedArtists, extracted.Remixers);
            }

            var parsed = SongPathParser.Parse(song.Filename, config.Collections);
            connections.AddRange(SongArtistAssembler.Assemble(
                song, parsed, creditCache, albumCache, title, config.Filtering.VariousArtistsIgnoreList));
            readyFilenames.Add(song.Filename);
        }

        runner.WarnOmitted(batchNumber, batch.Count, unresolved);

        if (readyFilenames.Count > 0)
        {
            await store.CommitTrackBatchAsync(readyFilenames, connections, CancellationToken.None).ConfigureAwait(false);
        }

        if (titleItems.Count > 0)
        {
            runner.CompleteSuccess(retryCount, readyFilenames.Count);
        }
        else
        {
            runner.CompleteWithoutLlm(readyFilenames.Count);
        }

        return unresolved.Count;
    }

    private static bool HasTitle(ClementineSong song) => !string.IsNullOrWhiteSpace(song.Title);

    private static IReadOnlyList<string> MainArtists(ClementineSong song, IReadOnlyDictionary<string, CreditDecomposition> creditCache)
    {
        var key = CacheKeyNormalizer.Normalize(song.Artist);
        return key.Length == 0 ? [] : creditCache[key].PrimaryArtists;
    }
}
