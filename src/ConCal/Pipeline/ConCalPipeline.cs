using System.Collections.Concurrent;
using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Pipeline.Execution;
using ConCal.Pipeline.Pass2;
using ConCal.Pipeline.Planning;
using ConCal.Pipeline.Stages;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace ConCal.Pipeline;

/// <summary>
/// The end-to-end run: read the Clementine library (before the output store is touched, so a missing library
/// creates no files), sync and plan, write the Startup Summary, run Stages 1A, 1B and 1C behind the upstream guard
/// (a fatal HTTP 401/403/404 or the circuit breaker halts the run at once),
/// decide the outcome, run or skip Pass 2, and write the Final Run Report.
/// </summary>
internal sealed class ConCalPipeline(
    IConnectionsStore store,
    IClementineLibraryReader reader,
    CreditDecompositionStage creditStage,
    AlbumCuratorStage albumStage,
    TrackAssemblyStage trackStage,
    ArtistNormalizationPass pass2,
    RunReportWriter writer,
    IConCalReporter reporter,
    IOptions<ConCalOptions> options,
    StartupContext startup,
    TimeProvider time)
{
    private const int MaxMessageLength = 300;
    private const int MaxListedSkipped = 20;
    private const int MaxFilenameLength = 120;

    public async Task<RunResult> RunAsync(CancellationToken shutdownToken)
    {
        var started = time.GetTimestamp();
        var config = options.Value;

        IReadOnlyList<ClementineSong> songs;
        try
        {
            songs = await reader.ReadAllSongsAsync(shutdownToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or SqliteException or UnauthorizedAccessException)
        {
            reporter.Write(
                ConCalLogLevel.Error,
                $"Could not open the Clementine library at {ConsoleTextSanitizer.Sanitize(config.Database.ClementineDbPath)}: "
                + ConsoleTextSanitizer.Sanitize(ex.Message, MaxMessageLength));
            return new RunResult(RunOutcome.CompletedWithErrors, ExitCodes.RuntimeFailure);
        }
        catch (OperationCanceledException) when (shutdownToken.IsCancellationRequested)
        {
            reporter.Write(
                ConCalLogLevel.Warning,
                "Run cancelled by user while reading the Clementine library; nothing was written.");
            return new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled);
        }

        var tally = new RunTally();
        try
        {
            return await RunFromLibraryAsync(songs, config, tally, started, shutdownToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (shutdownToken.IsCancellationRequested)
        {
            var summary = await TryGetSummaryAfterCancellationAsync().ConfigureAwait(false);
            WriteFinalReport(RunOutcome.CancelledByUser, Pass2Status.SkippedCancelledByUser, tally, summary, started);
            return new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled);
        }
    }

    private async Task<RunResult> RunFromLibraryAsync(
        IReadOnlyList<ClementineSong> songs, ConCalOptions config, RunTally tally, long started, CancellationToken shutdownToken)
    {
        await store.InitializeAsync(shutdownToken).ConfigureAwait(false);
        var library = PendingWorkPlanner.DeduplicateByFilename(songs);
        await store.SyncProcessingStatusAsync([.. library.Select(song => song.Filename)], shutdownToken).ConfigureAwait(false);
        var pendingFilenames = await store.GetPendingFilenamesAsync(shutdownToken).ConfigureAwait(false);
        var plan = PendingWorkPlanner.Build(library, pendingFilenames, config.Filtering);
        tally.PendingLibrarySongs = plan.PendingSongs.Count;
        tally.OrphanedPending = plan.OrphanedPending;

        var cachedCredits = await store.GetCachedCreditsAsync([.. plan.Credits.Select(c => c.CreditKey)], shutdownToken)
            .ConfigureAwait(false);
        var cachedAlbums = await store.GetCachedAlbumsAsync([.. plan.Albums.Select(a => a.AlbumKey)], shutdownToken)
            .ConfigureAwait(false);
        var creditCache = new ConcurrentDictionary<string, CreditDecomposition>(cachedCredits, StringComparer.Ordinal);
        var albumCache = new ConcurrentDictionary<string, AlbumCuratorResult>(cachedAlbums, StringComparer.Ordinal);
        List<CreditWorkItem> uncachedCredits = [.. plan.Credits.Where(c => !creditCache.ContainsKey(c.CreditKey))];
        List<AlbumWorkItem> uncachedAlbums = [.. plan.Albums.Where(a => !albumCache.ContainsKey(a.AlbumKey))];

        writer.WriteStartupSummary(new StartupSummary(
            startup.LoadedConfigFiles,
            config.Database.ClementineDbPath,
            config.Database.OutputDbPath,
            config.Llm.Model,
            plan.LibrarySongs.Count,
            plan.LibrarySongs.Count - plan.PendingSongs.Count,
            plan.PendingSongs.Count,
            plan.OrphanedPending,
            creditCache.Count,
            uncachedCredits.Count,
            albumCache.Count,
            uncachedAlbums.Count));

        RunOutcome outcome;
        using (var state = new PipelineRunState(shutdownToken, config.Llm.MaxConsecutiveBatchFailures))
        {
            tally.CreditStage = await creditStage.RunAsync(uncachedCredits, creditCache, state).ConfigureAwait(false);
            tally.AlbumStage = await albumStage.RunAsync(uncachedAlbums, albumCache, state).ConfigureAwait(false);

            // A halted run (shutdown, fatal LLM error or circuit breaker) skips Stage 1C, so it neither scans pending
            // songs for unresolved upstreams nor warns about them; Stage 1C itself reports the halt reason.
            IReadOnlyList<ClementineSong> eligible = [];
            if (!state.IsHalted)
            {
                (eligible, var skipped) = UpstreamDependencyGuard.Partition(plan.PendingSongs, creditCache, albumCache, config.Filtering);
                WarnSkipped(skipped);
            }

            var tracks = await trackStage.RunAsync(eligible, creditCache, albumCache, state).ConfigureAwait(false);
            tally.TrackStage = tracks.Telemetry;
            tally.CommittedTracks = tracks.CommittedTracks;
            outcome = DecideOutcome(state, tally);
        }

        var pass2Status = await RunOrSkipPass2Async(outcome, config, shutdownToken).ConfigureAwait(false);
        var summary = await store.GetSummaryAsync(CancellationToken.None).ConfigureAwait(false);
        WriteFinalReport(outcome, pass2Status, tally, summary, started);
        return new RunResult(outcome, ExitCodeFor(outcome));
    }

    private void WarnSkipped(IReadOnlyList<ClementineSong> skipped)
    {
        if (skipped.Count > MaxListedSkipped)
        {
            reporter.Write(
                ConCalLogLevel.Warning,
                $"Stage 1C: skipping {skipped.Count} tracks whose upstream credits or albums are unresolved: "
                + ConsoleTextSanitizer.JoinForLog(skipped.Select(song => song.Filename), MaxListedSkipped, MaxFilenameLength));
            return;
        }

        foreach (var song in skipped)
        {
            reporter.Write(
                ConCalLogLevel.Warning,
                $"Stage 1C: skipping track {ConsoleTextSanitizer.Sanitize(song.Filename, MaxFilenameLength)} (an upstream credit or album is unresolved)");
        }
    }

    /// <summary>
    /// First match wins: shutdown, fatal LLM error, circuit breaker, failed batches or remaining pending, then success.
    /// </summary>
    private static RunOutcome DecideOutcome(PipelineRunState state, RunTally tally) => state switch
    {
        { IsShutdownRequested: true } => RunOutcome.CancelledByUser,
        { IsFatalErrorHalted: true } => RunOutcome.HaltedByFatalError,
        { IsCircuitBreakerTripped: true } => RunOutcome.HaltedByCircuitBreaker,
        _ when tally.FailedBatches > 0 || tally.RemainingPending(fallback: 0) > 0 => RunOutcome.CompletedWithErrors,
        _ => RunOutcome.Completed,
    };

    private async Task<Pass2Status> RunOrSkipPass2Async(RunOutcome outcome, ConCalOptions config, CancellationToken shutdownToken)
    {
        var status = outcome switch
        {
            RunOutcome.CancelledByUser => Pass2Status.SkippedCancelledByUser,
            RunOutcome.HaltedByCircuitBreaker => Pass2Status.SkippedHaltedByCircuitBreaker,
            RunOutcome.HaltedByFatalError => Pass2Status.SkippedHaltedByFatalError,
            RunOutcome.CompletedWithErrors => Pass2Status.SkippedIncompletePass1,
            _ => config.Normalization.RunPass2OnCompletion ? Pass2Status.Completed : Pass2Status.DisabledByConfiguration,
        };

        if (status == Pass2Status.Completed)
        {
            writer.WritePass2Summary(await pass2.RunAsync(shutdownToken).ConfigureAwait(false));
        }
        else
        {
            writer.WritePass2Skipped(status);
        }

        return status;
    }

    /// <summary>Best effort: the store may be unreadable when cancellation interrupted its initialization.</summary>
    private async Task<ConnectionStoreSummary> TryGetSummaryAfterCancellationAsync()
    {
        try
        {
            return await store.GetSummaryAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            reporter.Write(
                ConCalLogLevel.Warning,
                "Could not read the connections summary after cancellation: " + ConsoleTextSanitizer.Sanitize(ex.Message, MaxMessageLength));
            return new ConnectionStoreSummary(0, 0, 0, 0, 0);
        }
    }

    private void WriteFinalReport(
        RunOutcome outcome, Pass2Status pass2Status, RunTally tally, ConnectionStoreSummary summary, long started) =>
        writer.WriteFinalReport(new FinalRunReport(
            outcome,
            pass2Status,
            tally.CommittedTracks,
            summary.ProcessedSongs,
            tally.RemainingPending(fallback: summary.PendingSongs),
            tally.OrphanedPending,
            summary.TotalConnections,
            summary.DistinctArtists,
            tally.CreditStage.Snapshot(),
            tally.AlbumStage.Snapshot(),
            tally.TrackStage.Snapshot(),
            time.GetElapsedTime(started)));

    private static int ExitCodeFor(RunOutcome outcome) => outcome switch
    {
        RunOutcome.Completed => ExitCodes.Success,
        RunOutcome.CancelledByUser => ExitCodes.Cancelled,
        _ => ExitCodes.RuntimeFailure,
    };

    /// <summary>What the run has learned so far; a cancelled run reports whatever was reached.</summary>
    private sealed class RunTally
    {
        /// <summary>Pending songs in the current library, or <see langword="null"/> before the plan exists.</summary>
        public int? PendingLibrarySongs { get; set; }

        public int OrphanedPending { get; set; }

        public int CommittedTracks { get; set; }

        public StageTelemetry CreditStage { get; set; } = new(0, 0);

        public StageTelemetry AlbumStage { get; set; } = new(0, 0);

        public StageTelemetry TrackStage { get; set; } = new(0, 0);

        public int FailedBatches => CreditStage.FailedBatches + AlbumStage.FailedBatches + TrackStage.FailedBatches;

        /// <summary>
        /// Library-scoped remaining pending (D2): pending library songs not committed this run. Before the plan exists
        /// only the store's own pending count is known, so <paramref name="fallback"/> is used.
        /// </summary>
        public int RemainingPending(int fallback) =>
            PendingLibrarySongs is { } pending ? pending - CommittedTracks : fallback;
    }
}
