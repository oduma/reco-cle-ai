using ConCal.Abstractions;
using ConCal.Domain;
using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Pipeline;
using ConCal.Tests.Pipeline.Orchestration.TestSupport;
using NSubstitute.Extensions;
using Microsoft.Data.Sqlite;

namespace ConCal.Tests.Pipeline.Orchestration;

public sealed class ConCalPipelineTests
{
    private const string Esc = "\u001b";

    public static TheoryData<Exception> ReaderFailures => new()
    {
        new FileNotFoundException($"missing{Esc}[31m file"),
        new SqliteException($"bad{Esc}[31m database", 26),
        new IOException($"locked{Esc}[31m"),
        new UnauthorizedAccessException($"denied{Esc}[31m"),
    };

    [Fact]
    public async Task Run_ReadsTheLibraryBeforeInitializingTheStore_ThenSyncsPlansAndReadsCaches()
    {
        using var h = new PipelineHarness();
        h.Library.Add(PipelineHarness.Song("a.mp3", artist: "A", album: "Al", title: "T"));
        List<string> order = [];
        h.Reader.When(r => r.ReadAllSongsAsync(Arg.Any<CancellationToken>())).Do(_ => order.Add("read"));
        h.Store.When(s => s.InitializeAsync(Arg.Any<CancellationToken>())).Do(_ => order.Add("init"));
        h.Store.When(s => s.SyncProcessingStatusAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())).Do(_ => order.Add("sync"));
        h.Store.When(s => s.GetPendingFilenamesAsync(Arg.Any<CancellationToken>())).Do(_ => order.Add("pending"));
        h.Store.When(s => s.GetCachedCreditsAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())).Do(_ => order.Add("credits"));
        h.Store.When(s => s.GetCachedAlbumsAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())).Do(_ => order.Add("albums"));

        await h.RunAsync();

        order.Should().Equal("read", "init", "sync", "pending", "credits", "albums");
        await h.Reader.Received(1).ReadAllSongsAsync(h.Shutdown.Token);
        await h.Store.Received(1).InitializeAsync(h.Shutdown.Token);
        await h.Store.Received(1).GetCachedCreditsAsync(
            Arg.Is<IReadOnlyCollection<string>>(k => k.SequenceEqual(new[] { "a" })), h.Shutdown.Token);
        await h.Store.Received(1).GetCachedAlbumsAsync(
            Arg.Is<IReadOnlyCollection<string>>(k => k.SequenceEqual(new[] { "al" })), h.Shutdown.Token);
    }

    [Theory]
    [MemberData(nameof(ReaderFailures))]
    public async Task Run_ReaderFailure_WritesSanitizedError_ReturnsExit1_TouchesNoStore_NoFinalReport(Exception failure)
    {
        using var h = new PipelineHarness();
        h.Options.Database.ClementineDbPath = $"/music/{Esc}]0;evil\u0007clementine.db";
        h.Reader.Configure().ReadAllSongsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException<IReadOnlyList<ClementineSong>>(failure));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CompletedWithErrors, ExitCodes.RuntimeFailure));
        h.Store.ReceivedCalls().Should().BeEmpty();
        h.GatewayCallCount.Should().Be(0);
        var expectedMessage = ConsoleTextSanitizer.Sanitize(failure.Message, 300);
        h.Reporter.Entries.Should().ContainSingle().Which.Should().Be(
            (ConCalLogLevel.Error, $"Could not open the Clementine library at /music/clementine.db: {expectedMessage}"));
        expectedMessage.Should().NotContain(Esc);
    }

    [Fact]
    public async Task Run_DuplicateLibraryFilenames_AreDeduplicatedBeforeSync()
    {
        using var h = new PipelineHarness();
        h.Library.AddRange(
        [
            PipelineHarness.Song("a.mp3"),
            PipelineHarness.Song("b.mp3"),
            PipelineHarness.Song("a.mp3", artist: "Dup"),
        ]);

        await h.RunAsync();

        h.SyncCalls().Should().ContainSingle().Which.Should().Equal("file:///music/a.mp3", "file:///music/b.mp3");
        h.ReportValue("Library songs").Should().StartWith("2 total | 0 processed | 2 pending | 0 orphaned pending");
    }

    [Fact]
    public async Task Run_NoPendingWork_MakesNoGatewayCalls_RunsPass2_Completed_Exit0()
    {
        using var h = new PipelineHarness();
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A", title: "T"), PipelineHarness.Song("b.mp3", artist: "B")]);
        h.SeedProcessed(h.Library.Select(s => s.Filename));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.Completed, ExitCodes.Success));
        h.GatewayCallCount.Should().Be(0);
        await h.Store.Received(1).ApplyArtistRenamesAsync(Arg.Any<IReadOnlyDictionary<string, string>>(), CancellationToken.None);
        h.Messages.Should().Contain("Pass 2 Summary");
        h.ReportValue("Library songs").Should().Be("2 total | 2 processed | 0 pending | 0 orphaned pending");
        h.ReportValue("Outcome").Should().Be("Completed");
        h.ReportValue("Pass 2").Should().Be("completed");
        h.ReportValue("Remaining pending").Should().Be("0");
        h.ReportValue("Total processed").Should().Be("2");
        h.ReportValue("Tracks processed (run)").Should().Be("0");
    }

    [Fact]
    public async Task Run_FullRun_WritesStartupSummary_ProcessesEverything_FinalReportWithClockElapsed()
    {
        using var h = new PipelineHarness();
        h.LoadedConfigFiles.Add("appsettings.local.json");
        h.Library.AddRange(
        [
            PipelineHarness.Song("1.mp3", artist: "Cached", album: "Album X", title: "One"),
            PipelineHarness.Song("2.mp3", artist: "Fresh", album: "Album X", title: "Two"),
            PipelineHarness.Song("3.mp3", artist: "Other", title: ""),
            PipelineHarness.Song("4.mp3", artist: "Old", album: "Old Album", title: "Four"),
        ]);
        h.SeedProcessed([h.Library[3].Filename]);
        h.StoredCredits["cached"] = new CreditDecomposition("cached", "Cached", ["Cached"], []);
        h.Reader.Configure().ReadAllSongsAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            h.Clock.Advance(TimeSpan.FromSeconds(95));
            return Task.FromResult<IReadOnlyList<ClementineSong>>(h.Library);
        });

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.Completed, ExitCodes.Success));
        h.Messages.Should().ContainInOrder(
            "Startup Summary",
            "  Config files loaded : appsettings.json, appsettings.local.json",
            $"  Clementine DB       : {PipelineHarness.ClementinePath}",
            $"  Output DB           : {PipelineHarness.OutputPath}",
            "  Model               : test-model",
            "  Library songs       : 4 total | 1 processed | 3 pending | 0 orphaned pending",
            "  Unique credits      : 1 cached | 2 uncached",
            "  Unique albums       : 0 cached | 1 uncached");
        h.GatewayCallCount.Should().Be(3);
        h.ReportValue("Tracks processed (run)").Should().Be("3");
        h.ReportValue("Total processed").Should().Be("4");
        h.ReportValue("Remaining pending").Should().Be("0");
        h.ReportValue("Total elapsed").Should().Be("00:01:35");
        h.Messages.Last().Should().StartWith("  Total    |");
    }

    [Fact]
    public async Task Run_CircuitBreakerTrips_HaltedExit1_Pass2SkippedHalted()
    {
        using var h = new PipelineHarness();
        h.Options.Llm.MaxConsecutiveBatchFailures = 1;
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A", album: "Al", title: "T")]);
        h.Gateway.Configure().DecomposeCreditsAsync(default!, default)
            .ReturnsForAnyArgs(Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException("boom", false, 0)));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.HaltedByCircuitBreaker, ExitCodes.RuntimeFailure));
        h.Messages.Should().Contain("Pass 2 skipped: run halted by circuit breaker");
        h.ReportValue("Outcome").Should().Be("Halted by circuit breaker");
        h.ReportValue("Remaining pending").Should().Be("1");
        await h.Gateway.DidNotReceiveWithAnyArgs().ExtractAlbumCuratorsAsync(default!, default);
        await h.Store.DidNotReceiveWithAnyArgs().ApplyArtistRenamesAsync(default!, default);
    }

    [Fact]
    public async Task Run_ShutdownTakesPrecedenceOverATrippedBreaker()
    {
        using var h = new PipelineHarness();
        h.Options.Llm.MaxConsecutiveBatchFailures = 1;
        h.Library.Add(PipelineHarness.Song("a.mp3", artist: "A"));
        h.Gateway.Configure().DecomposeCreditsAsync(default!, default).ReturnsForAnyArgs(_ =>
        {
            h.Shutdown.Cancel();
            return Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException("boom", false, 0));
        });

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CancelledByUser, ExitCodes.Cancelled));
        h.Messages.Should().Contain("Pass 2 skipped: run cancelled by user");
    }

    [Fact]
    public async Task Run_IsolatedCreditFailure_SkipsDependentSongsWithSanitizedWarning_CompletedWithErrors()
    {
        using var h = new PipelineHarness();
        h.Options.Llm.CreditBatchSize = 1;
        h.Library.AddRange(
        [
            PipelineHarness.Song("good.mp3", artist: "Good", title: "G"),
            PipelineHarness.Song($"bad{Esc}[2J.mp3", artist: "Bad", title: "B"),
        ]);
        h.Gateway.Configure().DecomposeCreditsAsync(default!, default).ReturnsForAnyArgs(ci =>
        {
            var batch = ci.ArgAt<IReadOnlyList<CreditBatchItem>>(0);
            return batch[0].RawCredit == "Bad"
                ? Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException("down", true, 2, 503))
                : PipelineHarness.EchoCredits(batch);
        });

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CompletedWithErrors, ExitCodes.RuntimeFailure));
        var warning = h.MessagesAt(ConCalLogLevel.Warning).Should().ContainSingle().Subject;
        warning.Should().Be("Stage 1C: skipping track file:///music/bad.mp3 (an upstream credit or album is unresolved)");
        await h.Store.Received(1).CommitTrackBatchAsync(
            Arg.Is<IReadOnlyCollection<string>>(f => f.SequenceEqual(new[] { "file:///music/good.mp3" })),
            Arg.Any<IReadOnlyCollection<SongArtistConnection>>(),
            CancellationToken.None);
        h.Messages.Should().Contain("Pass 2 skipped: Pass 1 incomplete, pending tracks remain");
        h.ReportValue("Outcome").Should().Be("Completed with errors");
        h.ReportValue("Remaining pending").Should().Be("1");
        h.ReportValue("Tracks processed (run)").Should().Be("1");
        await h.Store.DidNotReceiveWithAnyArgs().ApplyArtistRenamesAsync(default!, default);
    }

    [Fact]
    public async Task Run_MoreThanTwentySkippedSongs_AreReportedInOneJoinedWarning()
    {
        using var h = new PipelineHarness();
        h.Options.Llm.MaxConsecutiveBatchFailures = 100;
        h.Library.AddRange(Enumerable.Range(1, 21).Select(i => PipelineHarness.Song($"s{i:00}.mp3", artist: "Bad")));
        h.Gateway.Configure().DecomposeCreditsAsync(default!, default)
            .ReturnsForAnyArgs(Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException("down", true, 0)));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CompletedWithErrors, ExitCodes.RuntimeFailure));
        var warning = h.MessagesAt(ConCalLogLevel.Warning).Should().ContainSingle().Subject;
        warning.Should().StartWith("Stage 1C: skipping 21 tracks whose upstream credits or albums are unresolved: file:///music/s01.mp3, ");
        warning.Should().EndWith("file:///music/s20.mp3, ... (+1 more)");
        h.ReportValue("Remaining pending").Should().Be("21");
    }

    [Fact]
    public async Task Run_OmittedTitleId_LeavesTrackPending_CompletedWithErrors()
    {
        using var h = new PipelineHarness();
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A", title: "T")]);
        h.Gateway.Configure().ExtractTitleArtistsAsync(default!, default)
            .ReturnsForAnyArgs(Task.FromResult(new LlmBatchResult<TitleBatchResultItem>([], 0)));

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.CompletedWithErrors, ExitCodes.RuntimeFailure));
        h.ReportValue("Remaining pending").Should().Be("1");
        h.Messages.Should().Contain(m => m.StartsWith("  Total    |", StringComparison.Ordinal) && m.EndsWith("| " + "0".PadLeft(14), StringComparison.Ordinal));
        h.Messages.Should().Contain("Pass 2 skipped: Pass 1 incomplete, pending tracks remain");
    }

    [Fact]
    public async Task Run_Pass2Disabled_CompletedExit0_Pass2DisabledByConfiguration()
    {
        using var h = new PipelineHarness();
        h.Options.Normalization.RunPass2OnCompletion = false;
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A", title: "T")]);

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.Completed, ExitCodes.Success));
        h.Messages.Should().Contain("Pass 2 skipped: disabled by configuration");
        h.ReportValue("Pass 2").Should().Be("skipped (disabled by configuration)");
        await h.Store.DidNotReceiveWithAnyArgs().GetArtistNameFrequenciesAsync(default);
        await h.Store.DidNotReceiveWithAnyArgs().ApplyArtistRenamesAsync(default!, default);
    }

    [Fact]
    public async Task Run_OrphanedPendingRows_DoNotBlockCompletion_AndAreReported()
    {
        using var h = new PipelineHarness();
        h.PreExistingPending.Add("file:///music/deleted.mp3");
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A", title: "T")]);

        var result = await h.RunAsync();

        result.Should().Be(new RunResult(RunOutcome.Completed, ExitCodes.Success));
        h.ReportValue("Library songs").Should().Be("1 total | 0 processed | 1 pending | 1 orphaned pending");
        h.ReportValue("Orphaned pending").Should().Be("1");
        h.ReportValue("Remaining pending").Should().Be("0");
        h.Messages.Should().Contain("Pass 2 Summary");
    }

    [Fact]
    public async Task Run_UnexpectedCommitFailure_Propagates()
    {
        using var h = new PipelineHarness();
        h.Library.AddRange([PipelineHarness.Song("a.mp3", artist: "A", title: "T")]);
        h.Store.Configure().CommitTrackBatchAsync(default!, default!, default)
            .ReturnsForAnyArgs(Task.FromException(new InvalidOperationException("disk full")));

        var act = () => h.RunAsync();

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("disk full");
        h.Messages.Should().NotContain("Final Run Report");
    }
}
