using ConCal.Abstractions;
using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Pipeline;
using ConCal.Tests.Pipeline.Orchestration.TestSupport;
using NSubstitute.Extensions;

namespace ConCal.Tests.Pipeline.Orchestration;

/// <summary>
/// Issue #142 / Epic #138 FR-4, AC-13, AC-14: when Stage 1A or 1B has already halted the run, the upstream
/// dependency partition and its <c>[WRN] Stage 1C: skipping ...</c> lines are skipped entirely; isolated
/// non-halting failures still warn and commit eligible tracks.
/// </summary>
public sealed class ConCalPipelineHaltedStage1CTests
{
    private static ConCal.Domain.ClementineSong[] PendingSongs(int count) =>
        [.. Enumerable.Range(1, count).Select(i =>
            PipelineHarness.Song($"s{i:00}.mp3", artist: $"Artist {i}", album: $"Album {i}", title: $"T{i}"))];

    private static void AssertNoStage1CWork(PipelineHarness h, string reason)
    {
        h.MessagesAt(ConCalLogLevel.Warning).Should().BeEmpty("no unresolved-track partition runs on a halted run");
        h.Messages.Should().Contain($"Stage 1C (tracks) skipped: {reason}");
        h.Messages.Should().NotContain(m => m.StartsWith("Stage 1C: skipping", StringComparison.Ordinal));
        h.Gateway.ReceivedCalls().Should().NotContain(c => c.GetMethodInfo().Name == nameof(IConCalLlmGateway.ExtractTitleArtistsAsync));
        h.Store.ReceivedCalls().Should().NotContain(c => c.GetMethodInfo().Name == nameof(IConnectionsStore.CommitTrackBatchAsync));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(25)]
    public async Task FatalHaltInStage1A_EmitsNoStage1CWarnings(int songs)
    {
        using var h = new PipelineHarness();
        h.Library.AddRange(PendingSongs(songs));
        h.Gateway.Configure().DecomposeCreditsAsync(default!, default).ReturnsForAnyArgs(
            Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException("denied", false, 0, 403)));

        var result = await h.RunAsync();

        result.Outcome.Should().Be(RunOutcome.HaltedByFatalError);
        AssertNoStage1CWork(h, "halted by fatal LLM error");
    }

    [Fact]
    public async Task CircuitBreakerHaltInStage1B_EmitsNoStage1CWarnings()
    {
        using var h = new PipelineHarness();
        h.Options.Llm.MaxConsecutiveBatchFailures = 1;
        h.Library.AddRange(PendingSongs(3));
        h.Gateway.Configure().ExtractAlbumCuratorsAsync(default!, default).ReturnsForAnyArgs(
            Task.FromException<LlmBatchResult<AlbumBatchResultItem>>(new LlmBatchException("down", true, 3, 503)));

        var result = await h.RunAsync();

        result.Outcome.Should().Be(RunOutcome.HaltedByCircuitBreaker);
        AssertNoStage1CWork(h, "halted by circuit breaker");
    }

    [Fact]
    public async Task ShutdownDuringStage1B_EmitsNoStage1CWarnings()
    {
        using var h = new PipelineHarness();
        h.Library.AddRange(PendingSongs(3));
        h.Gateway.Configure().ExtractAlbumCuratorsAsync(default!, default).ReturnsForAnyArgs(ci =>
        {
            h.Shutdown.Cancel();
            return Task.FromCanceled<LlmBatchResult<AlbumBatchResultItem>>(ci.ArgAt<CancellationToken>(1));
        });

        var result = await h.RunAsync();

        result.Outcome.Should().Be(RunOutcome.CancelledByUser);
        AssertNoStage1CWork(h, "cancelled by user");
    }

    [Fact]
    public async Task IsolatedNonHaltingFailure_StillWarns_AndCommitsEligibleTracks()
    {
        using var h = new PipelineHarness();
        h.Options.Llm.CreditBatchSize = 1;
        h.Library.AddRange([
            PipelineHarness.Song("good.mp3", artist: "Good", title: "G"),
            PipelineHarness.Song("bad.mp3", artist: "Bad", title: "B"),
        ]);
        h.Gateway.Configure().DecomposeCreditsAsync(default!, default).ReturnsForAnyArgs(ci =>
        {
            var batch = ci.ArgAt<IReadOnlyList<CreditBatchItem>>(0);
            return batch[0].RawCredit == "Bad"
                ? Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException("bad request", false, 0, 400))
                : PipelineHarness.EchoCredits(batch);
        });

        var result = await h.RunAsync();

        result.Outcome.Should().Be(RunOutcome.CompletedWithErrors);
        h.MessagesAt(ConCalLogLevel.Warning).Should().Equal(
            "Stage 1C: skipping track file:///music/bad.mp3 (an upstream credit or album is unresolved)");
        await h.Store.Received(1).CommitTrackBatchAsync(
            Arg.Is<IReadOnlyCollection<string>>(f => f.SequenceEqual(new[] { "file:///music/good.mp3" })),
            Arg.Any<IReadOnlyCollection<ConCal.Domain.SongArtistConnection>>(),
            CancellationToken.None);
    }
}
