using ConCal.Abstractions;
using ConCal.Domain;
using ConCal.Pipeline.Stages;
using ConCal.Tests.Pipeline.Stages.TestSupport;

namespace ConCal.Tests.Pipeline.Stages;

public sealed class TrackAssemblyStageTests
{
    private const string Method = nameof(IConCalLlmGateway.ExtractTitleArtistsAsync);

    private static readonly Dictionary<string, CreditDecomposition> CreditCache = new(StringComparer.Ordinal)
    {
        ["artist a"] = new("artist a", "Artist A", ["Main A"], ["Feat A"]),
        ["artist b"] = new("artist b", "Artist B", ["Main B1", "Main B2"], []),
        ["comp"] = new("comp", "Comp", ["Composer C"], []),
    };

    private static readonly Dictionary<string, AlbumCuratorResult> AlbumCache = new(StringComparer.Ordinal)
    {
        ["mix album"] = new("mix album", "Mix Album", ["Curator M"]),
    };

    private static ClementineSong Song(string file, string title, string artist = "", string album = "", string composer = "") =>
        new($"file:///music/Pop-Compilations/{file}", title, artist, "", album, composer);

    private static List<(IReadOnlyCollection<string> Files, IReadOnlyCollection<SongArtistConnection> Connections, CancellationToken Token)> Commits(StageHarness h) =>
        [.. h.Store.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IConnectionsStore.CommitTrackBatchAsync))
            .Select(c => c.GetArguments())
            .Select(a => ((IReadOnlyCollection<string>)a[0]!, (IReadOnlyCollection<SongArtistConnection>)a[1]!, (CancellationToken)a[2]!))];

    private static List<SongArtistConnection> Expected(StageHarness h, ClementineSong song, TitleExtractionResult? title) =>
        [.. SongArtistAssembler.Assemble(
            song,
            SongPathParser.Parse(song.Filename, h.Options.Collections),
            CreditCache,
            AlbumCache,
            title,
            h.Options.Filtering.VariousArtistsIgnoreList)];

    [Fact]
    public async Task TitleItems_OnlyTitledSongs_TrimmedTitles_IdsOverTitlesOnly_MainArtistsFromCache()
    {
        using var h = new StageHarness(llm => llm.TrackBatchSize = 4);
        h.OnTitles((items, _) => StageHarness.EchoTitles(items));
        List<ClementineSong> songs =
        [
            Song("1.mp3", "   ", artist: "Artist A"),
            Song("2.mp3", "  Song Two (feat. X)  ", artist: " ARTIST A "),
            Song("3.mp3", "Song Three"),
            Song("4.mp3", "Song Four", artist: "Artist B"),
        ];

        await h.TrackStage().RunAsync(songs, CreditCache, AlbumCache, h.State);

        var batch = h.GatewayBatches<TitleBatchItem>(Method).Should().ContainSingle().Subject;
        batch.Select(i => i.Id).Should().Equal(0, 1, 2);
        batch.Select(i => i.Title).Should().Equal("Song Two (feat. X)", "Song Three", "Song Four");
        batch[0].MainArtists.Should().Equal("Main A");
        batch[1].MainArtists.Should().BeEmpty();
        batch[2].MainArtists.Should().Equal("Main B1", "Main B2");
    }

    [Fact]
    public async Task Success_CommitsAssemblerOutput_AtomicallyPerBatch_WithNone()
    {
        using var h = new StageHarness(llm => llm.TrackBatchSize = 2);
        h.OnTitles((items, _) => StageHarness.EchoTitles(items, retryCount: 1));
        List<ClementineSong> songs =
        [
            Song("1.mp3", "One", artist: "Artist A", album: "Mix Album", composer: "Comp"),
            Song("2.mp3", "", artist: "Artist B"),
            Song("3.mp3", " Three ", artist: "Artist B", album: "Mix Album"),
        ];

        var result = await h.TrackStage().RunAsync(songs, CreditCache, AlbumCache, h.State);

        var commits = Commits(h);
        commits.Should().HaveCount(2);
        commits.Should().AllSatisfy(c => c.Token.Should().Be(CancellationToken.None));
        commits[0].Files.Should().Equal(songs[0].Filename, songs[1].Filename);
        commits[0].Connections.Should().Equal(
            Expected(h, songs[0], new TitleExtractionResult(["Feat:One"], ["Rmx:One"]))
                .Concat(Expected(h, songs[1], null)));
        commits[1].Files.Should().Equal(songs[2].Filename);
        commits[1].Connections.Should().Equal(Expected(h, songs[2], new TitleExtractionResult(["Feat:Three"], ["Rmx:Three"])));
        commits[0].Connections.Should().Contain(c => c.IsCollection && c.ArtistName == "Curator M");

        result.Should().Be(new TrackStageResult(3, 0, result.Telemetry));
        result.Telemetry.ItemsResolved.Should().Be(3);
        result.Telemetry.ItemsTotal.Should().Be(3);
        result.Telemetry.TotalBatches.Should().Be(2);
        result.Telemetry.Requests.Should().Be(2);
        result.Telemetry.Retries.Should().Be(2);
    }

    [Fact]
    public async Task UntitledOnlyBatch_MakesNoLlmCall_StillCommits_UntaggedSongHasZeroConnections()
    {
        using var h = new StageHarness(llm =>
        {
            llm.TrackBatchSize = 2;
            llm.MaxConsecutiveBatchFailures = 1;
        });
        List<ClementineSong> songs = [Song("u.mp3", ""), Song("a.mp3", " ", artist: "Artist A")];

        var result = await h.TrackStage().RunAsync(songs, CreditCache, AlbumCache, h.State);

        h.Gateway.ReceivedCalls().Should().BeEmpty();
        var commit = Commits(h).Should().ContainSingle().Subject;
        commit.Files.Should().Equal(songs[0].Filename, songs[1].Filename);
        commit.Connections.Should().Equal(Expected(h, songs[1], null));
        Expected(h, songs[0], null).Should().BeEmpty();
        result.CommittedTracks.Should().Be(2);
        result.Telemetry.Requests.Should().Be(0);
        result.Telemetry.CompletedBatches.Should().Be(1);
        h.State.ConsecutiveFailures.Should().Be(0);
    }

    [Fact]
    public async Task OmittedTitleId_ExcludesOnlyThatSong_WarnsWithSanitizedFilename()
    {
        using var h = new StageHarness(llm => llm.TrackBatchSize = 3);
        h.OnTitles((items, _) => Task.FromResult(new LlmBatchResult<TitleBatchResultItem>(
            [new(1, [], []), new(1, ["dup"], []), new(42, ["ghost"], [])], 0)));
        var evil = new ClementineSong("file:///m/ev\u001b[31mil‮.mp3", "Evil", "", "", "", "");
        List<ClementineSong> songs = [evil, Song("ok.mp3", "Fine"), Song("plain.mp3", "")];

        var result = await h.TrackStage().RunAsync(songs, CreditCache, AlbumCache, h.State);

        var commit = Commits(h).Should().ContainSingle().Subject;
        commit.Files.Should().Equal(songs[1].Filename, songs[2].Filename);
        commit.Connections.Should().NotContain(c => c.ArtistName == "dup" || c.ArtistName == "ghost");
        h.StdoutLines.Should().ContainSingle(l => l.StartsWith("[WRN]"))
            .Which.Should().Be("[WRN] Stage 1C (tracks) batch 1/1: no LLM result for 1 of 3 tracks; left unresolved: file:///m/evil.mp3");
        result.CommittedTracks.Should().Be(2);
        result.UnresolvedTitles.Should().Be(1);
    }

    [Fact]
    public async Task AllTitlesOmitted_NoCommit()
    {
        using var h = new StageHarness();
        h.OnTitles((_, _) => Task.FromResult(new LlmBatchResult<TitleBatchResultItem>([], 0)));

        var result = await h.TrackStage().RunAsync([Song("1.mp3", "A"), Song("2.mp3", "B")], CreditCache, AlbumCache, h.State);

        Commits(h).Should().BeEmpty();
        result.CommittedTracks.Should().Be(0);
        result.UnresolvedTitles.Should().Be(2);
        result.Telemetry.Requests.Should().Be(1);
    }

    [Fact]
    public async Task LlmBatchException_NoCommitForThatBatch_ErrorListsFilenames()
    {
        using var h = new StageHarness(llm => llm.TrackBatchSize = 2);
        h.OnTitles((items, _) => items[0].Title == "Bad"
            ? Task.FromException<LlmBatchResult<TitleBatchResultItem>>(new LlmBatchException("nope", false, 0, 400, new Exception("SENTINEL-INNER")))
            : StageHarness.EchoTitles(items));
        List<ClementineSong> songs = [Song("1.mp3", "Bad"), Song("2.mp3", ""), Song("3.mp3", "Good")];

        var result = await h.TrackStage().RunAsync(songs, CreditCache, AlbumCache, h.State);

        Commits(h).Should().ContainSingle().Which.Files.Should().Equal(songs[2].Filename);
        h.StderrLines.Should().Equal(
            $"[ERR] Stage 1C (tracks) batch 1/2 failed (HTTP 400, transient=false, retries=0): nope. Affected tracks: {songs[0].Filename}, {songs[1].Filename}");
        h.AllOutput.Should().NotContain("SENTINEL-INNER");
        result.CommittedTracks.Should().Be(1);
        result.Telemetry.FailedBatches.Should().Be(1);
    }

    [Fact]
    public async Task CircuitBreaker_TripsOnce_StopsFurtherBatches()
    {
        using var h = new StageHarness(llm =>
        {
            llm.TrackBatchSize = 1;
            llm.MaxConsecutiveBatchFailures = 2;
        });
        h.OnTitles((_, _) => Task.FromException<LlmBatchResult<TitleBatchResultItem>>(new LlmBatchException("x", true, 0)));

        await h.TrackStage().RunAsync([Song("1.mp3", "A"), Song("2.mp3", "B"), Song("3.mp3", "C")], CreditCache, AlbumCache, h.State);

        h.GatewayBatches<TitleBatchItem>(Method).Should().HaveCount(2);
        h.StderrLines.Count(l => l.StartsWith("[CRT] Circuit breaker tripped")).Should().Be(1);
        Commits(h).Should().BeEmpty();
    }

    [Fact]
    public async Task HaltedOnEntry_SkipsWithReason_ZeroCalls()
    {
        using var h = new StageHarness();
        await h.Shutdown.CancelAsync();

        var result = await h.TrackStage().RunAsync([Song("1.mp3", "A")], CreditCache, AlbumCache, h.State);

        h.Gateway.ReceivedCalls().Should().BeEmpty();
        h.Store.ReceivedCalls().Should().BeEmpty();
        h.StdoutLines.Should().Equal("[INF] Stage 1C (tracks) skipped: cancelled by user");
        result.CommittedTracks.Should().Be(0);
        result.Telemetry.ItemsTotal.Should().Be(1);
    }

    [Fact]
    public async Task NoEligibleTracks_WritesLine_NoCalls()
    {
        using var h = new StageHarness();

        var result = await h.TrackStage().RunAsync([], CreditCache, AlbumCache, h.State);

        h.Gateway.ReceivedCalls().Should().BeEmpty();
        h.StdoutLines.Should().Equal("[INF] Stage 1C: nothing to commit (no eligible tracks)");
        result.Should().Be(new TrackStageResult(0, 0, result.Telemetry));
        result.Telemetry.Requests.Should().Be(0);
    }

    [Fact]
    public async Task Cancellation_OceOnCancelledToken_NoCommitNoFailure()
    {
        using var h = new StageHarness();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.OnTitles(async (_, ct) =>
        {
            started.SetResult();
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException("unreachable");
        });

        var run = h.TrackStage().RunAsync([Song("1.mp3", "A"), Song("2.mp3", "B"), Song("3.mp3", "C")], CreditCache, AlbumCache, h.State);
        await started.Task;
        await h.Shutdown.CancelAsync();
        var result = await run;

        Commits(h).Should().BeEmpty();
        h.Stderr.ToString().Should().BeEmpty();
        result.Telemetry.Requests.Should().Be(0);
        result.UnresolvedTitles.Should().Be(0);
    }

    [Fact]
    public async Task Cancellation_SuccessReleasedAfterShutdown_StillCommitsWithNone()
    {
        using var h = new StageHarness();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.OnTitles(async (items, _) =>
        {
            started.SetResult();
            await release.Task;
            return await StageHarness.EchoTitles(items);
        });
        List<ClementineSong> songs = [Song("1.mp3", "A"), Song("2.mp3", "B"), Song("3.mp3", "C")];

        var run = h.TrackStage().RunAsync(songs, CreditCache, AlbumCache, h.State);
        await started.Task;
        await h.Shutdown.CancelAsync();
        release.SetResult();
        var result = await run;

        var commit = Commits(h).Should().ContainSingle().Subject;
        commit.Token.Should().Be(CancellationToken.None);
        commit.Files.Should().Equal(songs[0].Filename, songs[1].Filename);
        result.CommittedTracks.Should().Be(2);
    }

    [Fact]
    public async Task Concurrency_PeakTwo_AndProgressLines()
    {
        using var h = new StageHarness(
            llm =>
            {
                llm.TrackBatchSize = 1;
                llm.MaxConcurrency = 2;
            },
            reportEveryNBatches: 3);
        var inFlight = 0;
        var peak = 0;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.OnTitles(async (items, _) =>
        {
            var now = Interlocked.Increment(ref inFlight);
            lock (gate)
            {
                peak = Math.Max(peak, now);
            }

            if (now == 2)
            {
                gate.TrySetResult();
            }

            await gate.Task;
            Interlocked.Decrement(ref inFlight);
            return await StageHarness.EchoTitles(items);
        });
        var songs = Enumerable.Range(1, 6).Select(i => Song($"{i}.mp3", $"T{i}")).ToList();

        var result = await h.TrackStage().RunAsync(songs, CreditCache, AlbumCache, h.State);

        peak.Should().Be(2);
        result.CommittedTracks.Should().Be(6);
        Commits(h).SelectMany(c => c.Files).Should().BeEquivalentTo(songs.Select(s => s.Filename));
        h.StdoutLines.Count(l => l.StartsWith("[INF] Stage 1C (tracks) batch ")).Should().Be(2);
        h.StdoutLines.Should().Contain(l => l.StartsWith("[INF] Stage 1C (tracks) batch 6/6 | tracks 6/6 (100.0%)"));
    }
}
