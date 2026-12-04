using ConCal.Pipeline;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;
using static ConCal.Tests.Integration.TestSupport.HappyPathLibrary;
using static ConCal.Tests.Integration.TestSupport.ReportText;

namespace ConCal.Tests.Integration;

/// <summary>Scenario 1 (AC-1, AC-5, AC-9, AC-11): a full run over a real fixture library.</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class HappyPathIntegrationTests : IDisposable
{
    private const string Main = "main artist";
    private const string Featured = "featured artist";
    private const string Curator = "curator";
    private const string Composer = "composer";
    private const string Remixer = "remixer";

    private readonly ConCalRunHarness _harness = new();

    public HappyPathIntegrationTests()
    {
        Seed(_harness);
        _harness.Gateway = CreateGateway();
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task FullRun_ExitsZero_AndPersistsTheExactSixTierRows_AfterPass2Merges()
    {
        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        run.Stderr.Should().BeEmpty();
        File.Exists(_harness.OutputDbPath).Should().BeTrue("the relative OutputDbPath resolves against the base directory");

        _harness.Output.Connections().Should().Equal(
            Row("Bonus", NotCollection, "/Music/Artist Name/Album", "Bonus Album", 0, "Björk", 1, Main),
            Row(FeaturedTitle, FeaturedAndRemix, "/Music/Jay-Z/Hits", "The Blueprint 3", 0, "Jay Z", 1, Main),
            Row(FeaturedTitle, FeaturedAndRemix, "/Music/Jay-Z/Hits", "The Blueprint 3", 0, "Rihanna", 2, Featured),
            Row(FeaturedTitle, FeaturedAndRemix, "/Music/Jay-Z/Hits", "The Blueprint 3", 0, "Kanye West", 3, Featured),
            Row(FeaturedTitle, FeaturedAndRemix, "/Music/Jay-Z/Hits", "The Blueprint 3", 0, "Shawn Carter", 4, Composer),
            Row(FeaturedTitle, FeaturedAndRemix, "/Music/Jay-Z/Hits", "The Blueprint 3", 0, "DJ Remixer", 5, Remixer),
            Row("Intro", VariousArtists, "/Music/Mixes/Fabric 50", VaAlbum, 0, "Jay Z", 1, Main),
            Row("Intro", VariousArtists, "/Music/Mixes/Fabric 50", VaAlbum, 0, "Curator One", 2, Curator),
            Row("Hyperballad", Collection, "/Music/Pop-Compilations/Album1", "Album1", 1, "Björk", 1, Main),
            Row(BlankTitleValue, BlankTitle, "/Music/R.E.M/Out of Time", "Out of Time", 0, "R.E.M.", 1, Main),
            Row(BlankTitleValue, BlankTitle, "/Music/R.E.M/Out of Time", "Out of Time", 0, "Michael Stipe", 2, Composer),
            Row("Drive", RemVariant, "/Music/REM/Automatic", "Automatic for the People", 0, "R.E.M.", 1, Main));
    }

    [Fact]
    public async Task FullRun_MarksEverySongProcessed_IncludingTheUntaggedSongWithNoRows()
    {
        await _harness.RunAsync();

        _harness.Output.ProcessingStatus().Should().HaveCount(7).And.OnlyContain(status => status.Value == 1);
        _harness.Output.ConnectionsFor(Untagged).Should().BeEmpty();
    }

    [Fact]
    public async Task FullRun_StoresVerbatimFilePaths_DecodedDirectories_AndDirectoryOnlyCollectionFlags()
    {
        await _harness.RunAsync();

        var collection = _harness.Output.ConnectionsFor(Collection).Should().ContainSingle().Subject;
        collection.FilePath.Should().Be("file:///Music/Pop-Compilations/Album1/track.flac");
        collection.IsCollection.Should().Be(1);

        var bonus = _harness.Output.ConnectionsFor(NotCollection).Should().ContainSingle().Subject;
        bonus.FilePath.Should().Be("file:///Music/Artist%20Name/Album/Pop-Compilations-Bonus.flac");
        bonus.DirectoryPath.Should().Be("/Music/Artist Name/Album");
        bonus.IsCollection.Should().Be(0, "only the directory, never the file name, decides collection membership");
    }

    [Fact]
    public async Task FullRun_RanksAreContiguousAndOneBased_ForEverySong()
    {
        await _harness.RunAsync();

        foreach (var song in _harness.Output.Connections().GroupBy(row => row.FilePath))
        {
            song.Select(row => row.ArtistRankOrder).Should().Equal(Enumerable.Range(1, song.Count()).Select(i => (long)i));
        }
    }

    [Fact]
    public async Task Prompt1_ReceivesEachDistinctCreditOnce_AndNeverTheVariousArtistsPlaceholder()
    {
        await _harness.RunAsync();

        _harness.Gateway.InputsFor(GatewayOperation.Credits).Should().BeEquivalentTo(
            "Björk", "Bjork", JayZCredit, "Jay-Z", "Shawn Carter", "Jay Z", "R.E.M.", "Michael Stipe", "REM");
        _harness.Gateway.InputsFor(GatewayOperation.Albums).Should().BeEquivalentTo(
            "Album1", "Bonus Album", "The Blueprint 3", VaAlbum, "Out of Time", "Automatic for the People");
    }

    [Fact]
    public async Task Prompt3_GetsTier1MainArtistsAsContext_AndNoItemForBlankOrMissingTitles()
    {
        await _harness.RunAsync();

        var call = _harness.Gateway.CallsFor(GatewayOperation.Titles).Should().ContainSingle().Subject;
        call.Inputs.Should().Equal("Bonus", FeaturedTitle, "Intro", "Hyperballad", "Drive");
        call.MainArtists[call.Inputs.ToList().IndexOf(FeaturedTitle)].Should().Equal("Jay-Z");
        call.MainArtists[call.Inputs.ToList().IndexOf("Intro")].Should().Equal("Jay Z");
        call.Inputs.Should().NotContain(title => string.IsNullOrWhiteSpace(title));
    }

    [Fact]
    public async Task VariousArtistsAlbumArtist_SuppressesTier3_WhileTier4CuratorsAreStillEmitted()
    {
        await _harness.RunAsync();

        var rows = _harness.Output.ConnectionsFor(VariousArtists);
        rows.Select(row => (row.ArtistName, row.ArtistType)).Should().Equal(("Jay Z", Main), ("Curator One", Curator));
        _harness.Output.Connections().Should().NotContain(row => row.ArtistName == "Various Artists");
    }

    [Fact]
    public async Task Pass2_MergesTheVariants_WithExactCounts_AndMakesNoGatewayCallAfterStage1C()
    {
        var run = await _harness.RunAsync();

        run.StdoutLines.Should().ContainInConsecutiveOrder(
            Info("Pass 2 Summary"),
            Info("  Distinct artists before : 12"),
            Info("  Merged variants         : 3"),
            Info("  Renamed variants        : 3"),
            Info("  Distinct artists after  : 9"),
            Info("  Updated rows            : 3"));

        var names = _harness.Output.Connections().Select(row => row.ArtistName).ToList();
        names.Should().NotContain(["Bjork", "REM", "Jay-Z"]);
        names.Should().Contain(["Björk", "R.E.M.", "Jay Z"]);

        var calls = _harness.Gateway.Calls;
        calls.Select(call => call.Operation).Should().Equal(
            GatewayOperation.Credits, GatewayOperation.Albums, GatewayOperation.Titles);
        calls.Should().OnlyContain(call => !call.StdoutAtCall.Contains("Stage 1C (tracks) batch 1/1"));
        run.Stdout.Should().Contain("Stage 1C (tracks) batch 1/1");
    }

    [Fact]
    public async Task Stdout_CarriesTheStartupSummary_ProgressLines_Pass2Summary_AndFinalRunReport()
    {
        var run = await _harness.RunAsync();

        run.StdoutLines.Should().ContainInConsecutiveOrder(
            Info("Startup Summary"),
            Info("  Config files loaded : appsettings.json"),
            Info($"  Clementine DB       : {_harness.Clementine.FilePath}"),
            Info($"  Output DB           : {_harness.OutputDbPath}"),
            Info("  Model               : test-model"),
            Info("  Library songs       : 7 total | 0 processed | 7 pending | 0 orphaned pending"),
            Info("  Unique credits      : 0 cached | 9 uncached"),
            Info("  Unique albums       : 0 cached | 6 uncached"));
        run.StdoutLines.Should().ContainInOrder(
            Info("Stage 1A (credits) batch 1/1 | resolved 9 (cached 0) | retries 0 | failed 0 | elapsed 00:00:00 | ETA 00:00:00"),
            Info("Stage 1B (albums) batch 1/1 | resolved 6 (cached 0) | retries 0 | failed 0 | elapsed 00:00:00 | ETA 00:00:00"),
            Info("Stage 1C (tracks) batch 1/1 | tracks 7/7 (100.0%) | n/a tracks/min | retries 0 | failed 0 | elapsed 00:00:00 | ETA 00:00:00"),
            Info("Pass 2 Summary"),
            Info("Final Run Report"));
        run.StdoutLines.Should().ContainInConsecutiveOrder(
            Info("Final Run Report"),
            Info("  Outcome                 : Completed"),
            Info("  Pass 2                  : completed"),
            Info("  Tracks processed (run)  : 7"),
            Info("  Total processed         : 7"),
            Info("  Remaining pending       : 0"),
            Info("  Orphaned pending        : 0"),
            Info("  Total connections       : 12"),
            Info("  Distinct artists        : 9"),
            Info("  Total elapsed           : 00:00:00"),
            Info("  Stage    | Requests | Retries | Failed batches"),
            Info("  Stage 1A |        1 |       0 |              0"),
            Info("  Stage 1B |        1 |       0 |              0"),
            Info("  Stage 1C |        1 |       0 |              0"),
            Info("  Total    |        3 |       0 |              0"));
        _harness.AssertNoSentinels();
    }

    private static ConnectionRow Row(
        string title, string filePath, string directory, string album, long isCollection, string artist, long rank, string type) =>
        new(title, filePath, directory, album, isCollection, artist, rank, type);
}
