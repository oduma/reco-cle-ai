using ConCal.Abstractions;
using ConCal.Domain;
using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Pipeline;
using ConCal.Tests.Pipeline.Orchestration.TestSupport;
using NSubstitute.Extensions;

namespace ConCal.Tests.Pipeline.Orchestration;

public sealed class ConCalPipelineCancellationTests
{
    private static readonly TimeSpan SafetyCap = TimeSpan.FromSeconds(10);

    public enum BlockedStage
    {
        Credits,
        Albums,
        Titles,
    }

    private static async Task<T> BlockUntilCancelled<T>(TaskCompletionSource entered, CancellationToken token)
    {
        entered.TrySetResult();
        await Task.Delay(Timeout.InfiniteTimeSpan, token);
        throw new InvalidOperationException("unreachable");
    }

    [Theory]
    [InlineData(BlockedStage.Credits)]
    [InlineData(BlockedStage.Albums)]
    [InlineData(BlockedStage.Titles)]
    public async Task Run_UserCancelsDuringAStage_Exit130_Pass2Skipped_FinalReportWritten(BlockedStage stage)
    {
        using var h = new PipelineHarness();
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A", album: "Al", title: "T")]);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        switch (stage)
        {
            case BlockedStage.Credits:
                h.Gateway.Configure().DecomposeCreditsAsync(default!, default)
                    .ReturnsForAnyArgs(ci => BlockUntilCancelled<LlmBatchResult<CreditBatchResultItem>>(entered, ci.ArgAt<CancellationToken>(1)));
                break;
            case BlockedStage.Albums:
                h.Gateway.Configure().ExtractAlbumCuratorsAsync(default!, default)
                    .ReturnsForAnyArgs(ci => BlockUntilCancelled<LlmBatchResult<AlbumBatchResultItem>>(entered, ci.ArgAt<CancellationToken>(1)));
                break;
            default:
                h.Gateway.Configure().ExtractTitleArtistsAsync(default!, default)
                    .ReturnsForAnyArgs(ci => BlockUntilCancelled<LlmBatchResult<TitleBatchResultItem>>(entered, ci.ArgAt<CancellationToken>(1)));
                break;
        }

        var run = h.RunAsync();
        await entered.Task.WaitAsync(SafetyCap);
        await h.Shutdown.CancelAsync();
        var result = await run.WaitAsync(SafetyCap);

        result.Should().Be(new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled));
        h.Messages.Should().Contain("Pass 2 skipped: run cancelled by user");
        h.ReportValue("Outcome").Should().Be("Cancelled by user");
        h.ReportValue("Pass 2").Should().Be("skipped (run cancelled by user)");
        h.ReportValue("Remaining pending").Should().Be("1");
        await h.Store.DidNotReceiveWithAnyArgs().CommitTrackBatchAsync(default!, default!, default);
        await h.Store.DidNotReceiveWithAnyArgs().ApplyArtistRenamesAsync(default!, default);
        await h.Store.Received(1).GetSummaryAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Run_ShutdownDuringStartupSync_Exit130_BestEffortReport_PendingFromStoreSummary()
    {
        using var h = new PipelineHarness();
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A"), PipelineHarness.Song("b.mp3", artist: "B")]);
        h.Store.Configure().SyncProcessingStatusAsync(default!, default).ReturnsForAnyArgs(ci =>
        {
            h.Shutdown.Cancel();
            return Task.FromCanceled<SyncStatusResult>(h.Shutdown.Token);
        });
        h.Store.Configure().GetSummaryAsync(Arg.Any<CancellationToken>()).Returns(new ConnectionStoreSummary(5, 2, 3, 10, 4));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled));
        h.GatewayCallCount.Should().Be(0);
        h.Messages.Should().NotContain("Startup Summary");
        h.Messages.Should().NotContain(m => m.StartsWith("Pass 2 skipped", StringComparison.Ordinal));
        h.ReportValue("Outcome").Should().Be("Cancelled by user");
        h.ReportValue("Pass 2").Should().Be("skipped (run cancelled by user)");
        h.ReportValue("Remaining pending").Should().Be("3");
        h.ReportValue("Orphaned pending").Should().Be("0");
        h.ReportValue("Total processed").Should().Be("2");
        h.ReportValue("Total connections").Should().Be("10");
        h.ReportValue("Distinct artists").Should().Be("4");
        await h.Store.Received(1).GetSummaryAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Run_ShutdownDuringCacheRead_Exit130_RemainingPendingScopedToLibrary()
    {
        using var h = new PipelineHarness();
        h.PreExistingPending.Add("file:///music/deleted.mp3");
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A"), PipelineHarness.Song("b.mp3", artist: "B")]);
        h.Store.Configure().GetCachedAlbumsAsync(default!, default).ReturnsForAnyArgs(_ =>
        {
            h.Shutdown.Cancel();
            return Task.FromCanceled<IReadOnlyDictionary<string, AlbumCuratorResult>>(h.Shutdown.Token);
        });

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled));
        h.ReportValue("Remaining pending").Should().Be("2");
        h.ReportValue("Orphaned pending").Should().Be("1");
    }

    [Fact]
    public async Task Run_ShutdownDuringPass2FrequencyRead_Exit130_NoRenames()
    {
        using var h = new PipelineHarness();
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A", title: "T")]);
        h.Store.Configure().GetArtistNameFrequenciesAsync(default).ReturnsForAnyArgs(_ =>
        {
            h.Shutdown.Cancel();
            return Task.FromCanceled<IReadOnlyDictionary<string, int>>(h.Shutdown.Token);
        });

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled));
        await h.Store.DidNotReceiveWithAnyArgs().ApplyArtistRenamesAsync(default!, default);
        h.ReportValue("Outcome").Should().Be("Cancelled by user");
        h.ReportValue("Tracks processed (run)").Should().Be("1");
        h.ReportValue("Remaining pending").Should().Be("0");
    }

    [Fact]
    public async Task Run_CancelledAndSummaryUnreadable_WritesSanitizedWarning_ReportsZeros()
    {
        using var h = new PipelineHarness();
        h.Library.Add(PipelineHarness.Song("a.mp3"));
        h.Store.Configure().InitializeAsync(default).ReturnsForAnyArgs(_ =>
        {
            h.Shutdown.Cancel();
            return Task.FromCanceled(h.Shutdown.Token);
        });
        h.Store.Configure().GetSummaryAsync(default)
            .ReturnsForAnyArgs(Task.FromException<ConnectionStoreSummary>(new InvalidOperationException("no such table\u001b[31m")));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled));
        h.MessagesAt(ConCalLogLevel.Warning).Should().ContainSingle()
            .Which.Should().Be("Could not read the connections summary after cancellation: no such table");
        h.ReportValue("Total processed").Should().Be("0");
        h.ReportValue("Remaining pending").Should().Be("0");
    }

    [Fact]
    public async Task Run_CancellationWithoutShutdown_Propagates()
    {
        using var h = new PipelineHarness();
        h.Store.Configure().SyncProcessingStatusAsync(default!, default)
            .ReturnsForAnyArgs(Task.FromException<SyncStatusResult>(new OperationCanceledException("not ours")));

        var act = () => h.RunAsync();

        await act.Should().ThrowAsync<OperationCanceledException>().WithMessage("not ours");
        h.Messages.Should().NotContain("Final Run Report");
    }

    [Fact]
    public async Task Run_ShutdownWhileReadingLibrary_Exit130_TouchesNoStore()
    {
        using var h = new PipelineHarness();
        h.Reader.Configure().ReadAllSongsAsync(default).ReturnsForAnyArgs(_ =>
        {
            h.Shutdown.Cancel();
            return Task.FromCanceled<IReadOnlyList<ClementineSong>>(h.Shutdown.Token);
        });

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled));
        h.Store.ReceivedCalls().Should().BeEmpty();
        h.Reporter.Entries.Should().ContainSingle().Which.Should().Be(
            (ConCalLogLevel.Warning, "Run cancelled by user while reading the Clementine library; nothing was written."));
    }

    [Fact]
    public async Task Run_ReaderCancellationWithoutShutdown_Propagates()
    {
        using var h = new PipelineHarness();
        h.Reader.Configure().ReadAllSongsAsync(default)
            .ReturnsForAnyArgs(Task.FromException<IReadOnlyList<ClementineSong>>(new OperationCanceledException("not ours")));

        var act = () => h.RunAsync();

        await act.Should().ThrowAsync<OperationCanceledException>();
        h.Store.ReceivedCalls().Should().BeEmpty();
    }
}
