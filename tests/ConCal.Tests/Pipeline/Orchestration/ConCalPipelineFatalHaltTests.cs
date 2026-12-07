using ConCal.Abstractions;
using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Pipeline;
using ConCal.Tests.Pipeline.Orchestration.TestSupport;
using NSubstitute.Extensions;

namespace ConCal.Tests.Pipeline.Orchestration;

/// <summary>
/// Issue #141 / Epic #138 FR-3.4, AC-12: a fatal HTTP 401/403/404 halts the whole run with
/// <see cref="RunOutcome.HaltedByFatalError"/>, exit code 1, Stages 1B/1C and Pass 2 skipped, and the fatal headline;
/// user shutdown still takes precedence.
/// </summary>
public sealed class ConCalPipelineFatalHaltTests
{
    private static Task<LlmBatchResult<CreditBatchResultItem>> FatalCredits(int status) =>
        Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException(
            $"DecomposeCredits failed after 0 retries: HTTP {status}.", isTransient: false, retryCount: 0, httpStatusCode: status));

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task Run_FatalStatusInStage1A_HaltsByFatalError_Exit1_SkipsEverythingDownstream(int status)
    {
        using var h = new PipelineHarness();
        h.Options.Llm.CreditBatchSize = 1;
        h.Library.AddRange(Enumerable.Range(1, 4).Select(i =>
            PipelineHarness.Song($"s{i}.mp3", artist: $"Artist {i}", album: $"Album {i}", title: $"T{i}")));
        h.Gateway.Configure().DecomposeCreditsAsync(default!, default).ReturnsForAnyArgs(_ => FatalCredits(status));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.HaltedByFatalError, ExitCodes.RuntimeFailure));
        h.GatewayCallCount.Should().Be(1, "batches 2..N never start");
        h.MessagesAt(ConCalLogLevel.Critical).Should().ContainSingle()
            .Which.Should().StartWith($"Run halted immediately on fatal HTTP {status} ");
        h.Messages.Should().Contain("Stage 1B (albums) skipped: halted by fatal LLM error")
            .And.Contain("Stage 1C (tracks) skipped: halted by fatal LLM error")
            .And.Contain("Pass 2 skipped: run halted by fatal LLM error");
        var errors = h.MessagesAt(ConCalLogLevel.Error);
        errors.Last().Should().Be("Run halted by fatal LLM error: non-transient provider rejection. See the Final Run Report below.");
        h.ReportValue("Outcome").Should().Be("Halted by fatal LLM error");
        h.ReportValue("Pass 2").Should().Be("skipped (run halted by fatal LLM error)");
        await h.Gateway.DidNotReceiveWithAnyArgs().ExtractAlbumCuratorsAsync(default!, default);
        await h.Gateway.DidNotReceiveWithAnyArgs().ExtractTitleArtistsAsync(default!, default);
        await h.Store.DidNotReceiveWithAnyArgs().CommitTrackBatchAsync(default!, default!, default);
        await h.Store.DidNotReceiveWithAnyArgs().ApplyArtistRenamesAsync(default!, default);
    }

    [Fact]
    public async Task Run_FatalStatusInStage1B_HaltsByFatalError_SkipsStage1C()
    {
        using var h = new PipelineHarness();
        h.Library.Add(PipelineHarness.Song("a.mp3", artist: "A", album: "Al", title: "T"));
        h.Gateway.Configure().ExtractAlbumCuratorsAsync(default!, default).ReturnsForAnyArgs(
            Task.FromException<LlmBatchResult<AlbumBatchResultItem>>(new LlmBatchException("x", false, 0, 403)));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.HaltedByFatalError, ExitCodes.RuntimeFailure));
        h.Messages.Should().Contain("Stage 1C (tracks) skipped: halted by fatal LLM error");
        await h.Gateway.DidNotReceiveWithAnyArgs().ExtractTitleArtistsAsync(default!, default);
    }

    [Fact]
    public async Task Run_FatalStatusInStage1C_HaltsByFatalError()
    {
        using var h = new PipelineHarness();
        h.Options.Llm.TrackBatchSize = 1;
        h.Library.AddRange([
            PipelineHarness.Song("a.mp3", artist: "A", title: "T1"),
            PipelineHarness.Song("b.mp3", artist: "A", title: "T2"),
        ]);
        h.Gateway.Configure().ExtractTitleArtistsAsync(default!, default).ReturnsForAnyArgs(
            Task.FromException<LlmBatchResult<TitleBatchResultItem>>(new LlmBatchException("x", false, 0, 404)));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.HaltedByFatalError, ExitCodes.RuntimeFailure));
        await h.Gateway.ReceivedWithAnyArgs(1).ExtractTitleArtistsAsync(default!, default);
        h.MessagesAt(ConCalLogLevel.Critical).Should().ContainSingle().Which.Should().Contain("Llm:Model");
    }

    [Fact]
    public async Task Run_ShutdownTakesPrecedenceOverAFatalError()
    {
        using var h = new PipelineHarness();
        h.Library.Add(PipelineHarness.Song("a.mp3", artist: "A"));
        h.Gateway.Configure().DecomposeCreditsAsync(default!, default).ReturnsForAnyArgs(_ =>
        {
            h.Shutdown.Cancel();
            return FatalCredits(403);
        });

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled));
        h.Messages.Should().Contain("Pass 2 skipped: run cancelled by user");
    }

    [Fact]
    public async Task Run_Isolated400_StaysPerBatch_CompletedWithErrors()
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

        result.Should().Be(new RunResult(RunOutcome.CompletedWithErrors, ExitCodes.RuntimeFailure));
        h.MessagesAt(ConCalLogLevel.Critical).Should().BeEmpty();
        h.ReportValue("Tracks processed (run)").Should().Be("1");
    }
}
