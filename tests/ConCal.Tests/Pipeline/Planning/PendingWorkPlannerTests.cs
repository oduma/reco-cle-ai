using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Pipeline.Planning;
using static ConCal.Tests.Pipeline.Planning.Songs;

namespace ConCal.Tests.Pipeline.Planning;

public sealed class PendingWorkPlannerTests
{
    private const string BjorkNfc = "Björk";
    private const string BjorkNfd = "Björk";

    private static readonly FilteringOptions Filtering = new();

    private static HashSet<string> Pending(params string[] filenames) => new(filenames, StringComparer.Ordinal);

    // ---- DeduplicateByFilename -------------------------------------------------------------

    [Fact]
    public void Deduplicate_KeepsFirstOccurrence_AndPreservesOrder()
    {
        var first = Song("b", artist: "first");
        var songs = new[] { first, Song("a"), Song("b", artist: "second"), Song("c") };

        var result = PendingWorkPlanner.DeduplicateByFilename(songs);

        result.Select(s => s.Filename).Should().Equal("b", "a", "c");
        result[0].Should().BeSameAs(first);
    }

    [Fact]
    public void Deduplicate_IsOrdinal_SoCaseVariantsStayDistinct()
    {
        var result = PendingWorkPlanner.DeduplicateByFilename([Song("a"), Song("A")]);

        result.Select(s => s.Filename).Should().Equal("a", "A");
    }

    [Fact]
    public void Deduplicate_EmptyInput_GivesEmptyList()
        => PendingWorkPlanner.DeduplicateByFilename([]).Should().BeEmpty();

    // ---- RequiredCreditKeys / RequiredAlbumKey ---------------------------------------------

    [Fact]
    public void RequiredCreditKeys_ReturnsArtistAlbumArtistComposer_Normalised_InOrder()
    {
        var song = Song("f", artist: " Artist ", albumArtist: "ALBUM Artist", composer: "Composer");

        PendingWorkPlanner.RequiredCreditKeys(song, Filtering)
            .Should().Equal("artist", "album artist", "composer");
    }

    [Fact]
    public void RequiredCreditKeys_SkipsIgnoredVariousArtistsAlbumArtist()
    {
        var song = Song("f", artist: "Artist", albumArtist: " va ", composer: "Composer");

        PendingWorkPlanner.RequiredCreditKeys(song, Filtering).Should().Equal("artist", "composer");
    }

    [Fact]
    public void RequiredCreditKeys_SkipsBlankFields_AndDeduplicates()
    {
        var song = Song("f", artist: BjorkNfc, albumArtist: BjorkNfd, composer: "  ");

        PendingWorkPlanner.RequiredCreditKeys(song, Filtering).Should().Equal("björk");
    }

    [Fact]
    public void RequiredCreditKeys_UntaggedSong_IsEmpty()
        => PendingWorkPlanner.RequiredCreditKeys(Song("f"), Filtering).Should().BeEmpty();

    [Fact]
    public void RequiredCreditKeys_HonoursCustomIgnoreList()
    {
        var filtering = new FilteringOptions { VariousArtistsIgnoreList = ["Mixed"] };
        var song = Song("f", albumArtist: "Various Artists");

        PendingWorkPlanner.RequiredCreditKeys(song, filtering).Should().Equal("various artists");
    }

    [Fact]
    public void RequiredAlbumKey_NormalisesAlbum()
        => PendingWorkPlanner.RequiredAlbumKey(Song("f", album: "  Homo GENUS ")).Should().Be("homo genus");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RequiredAlbumKey_BlankAlbum_IsNull(string album)
        => PendingWorkPlanner.RequiredAlbumKey(Song("f", album: album)).Should().BeNull();

    // ---- Build -----------------------------------------------------------------------------

    [Fact]
    public void Build_PendingSongs_FollowLibraryOrder_AndDeduplicateLibrary()
    {
        var library = new[] { Song("c"), Song("a"), Song("b"), Song("a", artist: "dup") };

        var plan = PendingWorkPlanner.Build(library, Pending("b", "c"), Filtering);

        plan.LibrarySongs.Select(s => s.Filename).Should().Equal("c", "a", "b");
        plan.PendingSongs.Select(s => s.Filename).Should().Equal("c", "b");
    }

    [Fact]
    public void Build_CountsOrphanedPending()
    {
        var plan = PendingWorkPlanner.Build([Song("a"), Song("b")], Pending("a", "gone1", "gone2", "B"), Filtering);

        plan.OrphanedPending.Should().Be(3);
        plan.PendingSongs.Select(s => s.Filename).Should().Equal("a");
    }

    [Fact]
    public void Build_CreditRepeatedAcrossFieldsSongsCaseWhitespaceAndUnicodeForms_ProducesOneKey()
    {
        var library = new[]
        {
            Song("1", artist: $"  {BjorkNfc} ", albumArtist: BjorkNfd, composer: " BJÖRK "),
            Song("2", artist: BjorkNfd, albumArtist: " BJÖRK ", composer: BjorkNfc),
        };

        var plan = PendingWorkPlanner.Build(library, Pending("1", "2"), Filtering);

        plan.Credits.Should().Equal(new CreditWorkItem("björk", BjorkNfc));
    }

    [Fact]
    public void Build_FirstSeenTrimmedRawWins_InArtistAlbumArtistComposerOrder()
    {
        var library = new[]
        {
            Song("1", artist: " Zed ", albumArtist: "Yan", composer: "Xu"),
            Song("2", artist: "ZED", albumArtist: "Wim", composer: "yan"),
        };

        var plan = PendingWorkPlanner.Build(library, Pending("1", "2"), Filtering);

        plan.Credits.Should().Equal(
            new CreditWorkItem("zed", "Zed"),
            new CreditWorkItem("yan", "Yan"),
            new CreditWorkItem("xu", "Xu"),
            new CreditWorkItem("wim", "Wim"));
    }

    [Fact]
    public void Build_VariousArtistsAlbumArtist_ContributesNoKey_ButSameStringAsArtistDoes()
    {
        var library = new[]
        {
            Song("1", artist: "Solo", albumArtist: "Various Artists"),
            Song("2", artist: "Duo", albumArtist: " va "),
            Song("3", artist: "Various Artists"),
        };

        var plan = PendingWorkPlanner.Build(library, Pending("1", "2", "3"), Filtering);

        plan.Credits.Select(c => c.CreditKey).Should().Equal("solo", "duo", "various artists");
    }

    [Fact]
    public void Build_BlankAndWhitespaceFields_AreSkipped()
    {
        var library = new[] { Song("1", artist: "  ", albumArtist: "", album: " \t ", composer: "   ") };

        var plan = PendingWorkPlanner.Build(library, Pending("1"), Filtering);

        plan.Credits.Should().BeEmpty();
        plan.Albums.Should().BeEmpty();
        plan.PendingSongs.Should().ContainSingle();
    }

    [Fact]
    public void Build_AlbumKeys_AreDeduplicated_FirstSeenTrimmedRawWins()
    {
        var library = new[]
        {
            Song("1", album: " Debut "),
            Song("2", album: "DEBUT"),
            Song("3", album: "Post"),
        };

        var plan = PendingWorkPlanner.Build(library, Pending("1", "2", "3"), Filtering);

        plan.Albums.Should().Equal(new AlbumWorkItem("debut", "Debut"), new AlbumWorkItem("post", "Post"));
    }

    [Fact]
    public void Build_NonPendingSongs_ContributeNothing()
    {
        var library = new[] { Song("done", artist: "Done", album: "Done Album"), Song("todo", artist: "Todo") };

        var plan = PendingWorkPlanner.Build(library, Pending("todo"), Filtering);

        plan.Credits.Select(c => c.CreditKey).Should().Equal("todo");
        plan.Albums.Should().BeEmpty();
    }

    [Fact]
    public void Build_NoPending_GivesEmptyWork()
    {
        var plan = PendingWorkPlanner.Build([Song("a", artist: "A")], Pending(), Filtering);

        plan.LibrarySongs.Should().ContainSingle();
        plan.PendingSongs.Should().BeEmpty();
        plan.Credits.Should().BeEmpty();
        plan.Albums.Should().BeEmpty();
        plan.OrphanedPending.Should().Be(0);
    }
}
