using ConCal.Domain;

namespace ConCal.Tests.Domain;

/// <summary>
/// Epic #94 FR-7 / AC-9 / AC-10, Sub-Issue #104: the deterministic six-tier song-artist assembler.
/// Pure domain code: records and dictionaries are instantiated directly, no mocks. All caches are
/// keyed with <see cref="CacheKeyNormalizer.Normalize"/> exactly as the production pipeline does.
/// </summary>
public sealed class SongArtistAssemblerTests
{
    private static readonly IReadOnlyCollection<string> DefaultIgnoreList =
        ["VA", "V.A.", "Various", "Various Artists", "Various Artist", "Compilation"];

    private static readonly ParsedSongPath DefaultPath = new("file:///music/Raw%20Dir/song.mp3", "/music/Raw Dir", false);

    // ---------------------------------------------------------------------------------------
    // Builders
    // ---------------------------------------------------------------------------------------

    private static ClementineSong Song(
        string artist = "",
        string albumArtist = "",
        string album = "",
        string composer = "",
        string title = "Song Title",
        string filename = "/music/Raw Dir/song.mp3") =>
        new(filename, title, artist, albumArtist, album, composer);

    private sealed class CreditCacheBuilder
    {
        public Dictionary<string, CreditDecomposition> Cache { get; } = new();

        public CreditCacheBuilder Add(string raw, string[] primary, string[]? featured = null)
        {
            var key = CacheKeyNormalizer.Normalize(raw);
            Cache[key] = new CreditDecomposition(key, raw, primary, featured ?? []);
            return this;
        }

        public CreditCacheBuilder AddRawKey(string key, string[] primary, string[]? featured = null)
        {
            Cache[key] = new CreditDecomposition(key, key, primary, featured ?? []);
            return this;
        }
    }

    private sealed class AlbumCacheBuilder
    {
        public Dictionary<string, AlbumCuratorResult> Cache { get; } = new();

        public AlbumCacheBuilder Add(string raw, params string[] curators)
        {
            var key = CacheKeyNormalizer.Normalize(raw);
            Cache[key] = new AlbumCuratorResult(key, raw, curators);
            return this;
        }

        public AlbumCacheBuilder AddRawKey(string key, params string[] curators)
        {
            Cache[key] = new AlbumCuratorResult(key, key, curators);
            return this;
        }
    }

    private static IReadOnlyList<SongArtistConnection> Assemble(
        ClementineSong song,
        CreditCacheBuilder? credits = null,
        AlbumCacheBuilder? albums = null,
        TitleExtractionResult? title = null,
        IReadOnlyCollection<string>? ignoreList = null,
        ParsedSongPath? path = null) =>
        SongArtistAssembler.Assemble(
            song,
            path ?? DefaultPath,
            (credits ?? new CreditCacheBuilder()).Cache,
            (albums ?? new AlbumCacheBuilder()).Cache,
            title,
            ignoreList ?? DefaultIgnoreList);

    private static List<(string Name, ArtistType Type, int Rank)> Rows(IReadOnlyList<SongArtistConnection> result) =>
        result.Select(r => (r.ArtistName, r.ArtistType, r.ArtistRankOrder)).ToList();

    private static TitleExtractionResult Title(string[]? featured = null, string[]? remixers = null) =>
        new(featured ?? [], remixers ?? []);

    // ---------------------------------------------------------------------------------------
    // Argument validation
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void Assemble_NullSong_ThrowsArgumentNullException()
    {
        var act = () => SongArtistAssembler.Assemble(
            null!, DefaultPath, new Dictionary<string, CreditDecomposition>(),
            new Dictionary<string, AlbumCuratorResult>(), null, DefaultIgnoreList);

        act.Should().Throw<ArgumentNullException>().WithParameterName("song");
    }

    [Fact]
    public void Assemble_NullParsedPath_ThrowsArgumentNullException()
    {
        var act = () => SongArtistAssembler.Assemble(
            Song(), null!, new Dictionary<string, CreditDecomposition>(),
            new Dictionary<string, AlbumCuratorResult>(), null, DefaultIgnoreList);

        act.Should().Throw<ArgumentNullException>().WithParameterName("parsedPath");
    }

    [Fact]
    public void Assemble_NullCreditCache_ThrowsArgumentNullException()
    {
        var act = () => SongArtistAssembler.Assemble(
            Song(), DefaultPath, null!,
            new Dictionary<string, AlbumCuratorResult>(), null, DefaultIgnoreList);

        act.Should().Throw<ArgumentNullException>().WithParameterName("creditCache");
    }

    [Fact]
    public void Assemble_NullAlbumCache_ThrowsArgumentNullException()
    {
        var act = () => SongArtistAssembler.Assemble(
            Song(), DefaultPath, new Dictionary<string, CreditDecomposition>(),
            null!, null, DefaultIgnoreList);

        act.Should().Throw<ArgumentNullException>().WithParameterName("albumCache");
    }

    [Fact]
    public void Assemble_NullIgnoreList_ThrowsArgumentNullException()
    {
        var act = () => SongArtistAssembler.Assemble(
            Song(), DefaultPath, new Dictionary<string, CreditDecomposition>(),
            new Dictionary<string, AlbumCuratorResult>(), null, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("variousArtistsIgnoreList");
    }

    [Fact]
    public void Assemble_NullTitleExtraction_IsAccepted()
    {
        var act = () => Assemble(Song(), title: null);

        act.Should().NotThrow();
    }

    // ---------------------------------------------------------------------------------------
    // Tier 1: MainArtist
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void Tier1_EmitsPrimaryArtistsInOrderAsMainArtist()
    {
        var credits = new CreditCacheBuilder().Add("Daft Punk & Justice", ["Daft Punk", "Justice"]);

        var result = Assemble(Song(artist: "Daft Punk & Justice"), credits);

        Rows(result).Should().Equal(
            ("Daft Punk", ArtistType.MainArtist, 1),
            ("Justice", ArtistType.MainArtist, 2));
    }

    [Fact]
    public void Tier1_DuplicatePrimaryDifferingInCaseAndPadding_IsDedupedKeepingFirstCasing()
    {
        var credits = new CreditCacheBuilder().Add("Daft Punk", ["Daft Punk", "daft punk "]);

        var result = Assemble(Song(artist: "Daft Punk"), credits);

        Rows(result).Should().Equal(("Daft Punk", ArtistType.MainArtist, 1));
    }

    [Fact]
    public void Tier1_NamesAreTrimmedOnEmission()
    {
        var credits = new CreditCacheBuilder().Add("X", ["  Padded Name\t"]);

        var result = Assemble(Song(artist: "X"), credits);

        Rows(result).Should().Equal(("Padded Name", ArtistType.MainArtist, 1));
    }

    [Fact]
    public void Tier1_LookupUsesNormalizedArtistField()
    {
        var credits = new CreditCacheBuilder().AddRawKey("daft punk", ["Daft Punk"]);

        var result = Assemble(Song(artist: "  DAFT Punk  "), credits);

        Rows(result).Should().Equal(("Daft Punk", ArtistType.MainArtist, 1));
    }

    [Fact]
    public void Tier1_NullAndWhitespaceEntriesInCachedList_AreSkipped()
    {
        var credits = new CreditCacheBuilder().Add("X", ["A", null!, "", "   ", "B"]);

        var result = Assemble(Song(artist: "X"), credits);

        Rows(result).Should().Equal(
            ("A", ArtistType.MainArtist, 1),
            ("B", ArtistType.MainArtist, 2));
    }

    // ---------------------------------------------------------------------------------------
    // Tier 2: FeaturedArtist
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void Tier2_CreditFeaturedComeBeforeTitleFeatured()
    {
        var credits = new CreditCacheBuilder().Add("Main", ["Main"], ["Credit Guest 1", "Credit Guest 2"]);
        var title = Title(featured: ["Title Guest 1", "Title Guest 2"]);

        var result = Assemble(Song(artist: "Main"), credits, title: title);

        Rows(result).Should().Equal(
            ("Main", ArtistType.MainArtist, 1),
            ("Credit Guest 1", ArtistType.FeaturedArtist, 2),
            ("Credit Guest 2", ArtistType.FeaturedArtist, 3),
            ("Title Guest 1", ArtistType.FeaturedArtist, 4),
            ("Title Guest 2", ArtistType.FeaturedArtist, 5));
    }

    [Fact]
    public void Tier2_ArtistsAlreadyInTier1_AreSuppressedCaseInsensitively()
    {
        var credits = new CreditCacheBuilder().Add("Main", ["Daft Punk"], ["DAFT PUNK ", "Guest"]);
        var title = Title(featured: [" daft punk"]);

        var result = Assemble(Song(artist: "Main"), credits, title: title);

        Rows(result).Should().Equal(
            ("Daft Punk", ArtistType.MainArtist, 1),
            ("Guest", ArtistType.FeaturedArtist, 2));
    }

    [Fact]
    public void Tier2_DuplicatesAcrossCreditAndTitle_AreDedupedKeepingFirstSeenCasing()
    {
        var credits = new CreditCacheBuilder().Add("Main", ["Main"], ["Romanthony", "romanthony"]);
        var title = Title(featured: ["ROMANTHONY", "Todd Edwards", " todd edwards "]);

        var result = Assemble(Song(artist: "Main"), credits, title: title);

        Rows(result).Should().Equal(
            ("Main", ArtistType.MainArtist, 1),
            ("Romanthony", ArtistType.FeaturedArtist, 2),
            ("Todd Edwards", ArtistType.FeaturedArtist, 3));
    }

    [Fact]
    public void Tier2_NullTitleExtraction_TreatedAsEmptyAndCreditFeaturedStillEmitted()
    {
        var credits = new CreditCacheBuilder().Add("Main", ["Main"], ["Guest"]);

        var result = Assemble(Song(artist: "Main"), credits, title: null);

        Rows(result).Should().Equal(
            ("Main", ArtistType.MainArtist, 1),
            ("Guest", ArtistType.FeaturedArtist, 2));
    }

    [Fact]
    public void Tier2_TitleFeaturedEmittedEvenWhenArtistCreditIsCacheMiss()
    {
        var result = Assemble(Song(artist: "Uncached"), title: Title(featured: ["Title Guest"]));

        Rows(result).Should().Equal(("Title Guest", ArtistType.FeaturedArtist, 1));
    }

    [Fact]
    public void Tier2_NullAndWhitespaceEntries_AreSkipped()
    {
        var credits = new CreditCacheBuilder().Add("Main", ["Main"], [null!, "  ", "Guest"]);
        var title = Title(featured: ["", null!, "\t", "Title Guest"]);

        var result = Assemble(Song(artist: "Main"), credits, title: title);

        Rows(result).Should().Equal(
            ("Main", ArtistType.MainArtist, 1),
            ("Guest", ArtistType.FeaturedArtist, 2),
            ("Title Guest", ArtistType.FeaturedArtist, 3));
    }

    // ---------------------------------------------------------------------------------------
    // Tier 3: Curator from AlbumArtist
    // ---------------------------------------------------------------------------------------

    [Theory]
    [InlineData("Various Artists")]
    [InlineData(" various artists ")]
    [InlineData("V.A.")]
    [InlineData("va")]
    public void Tier3_VariousArtistsAlbumArtist_SkipsLookupEvenWhenCacheContainsTheKey(string albumArtist)
    {
        var credits = new CreditCacheBuilder().Add(albumArtist, ["VA Ghost"], ["VA Ghost Featured"]);

        var result = Assemble(Song(albumArtist: albumArtist), credits);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Tier3_CustomIgnoreList_IsHonoured()
    {
        var credits = new CreditCacheBuilder().Add("Label Sampler", ["Ghost"]);

        var result = Assemble(Song(albumArtist: "Label Sampler"), credits, ignoreList: [" label sampler "]);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Tier3_EmptyIgnoreList_LooksUpNormalAlbumArtist()
    {
        var credits = new CreditCacheBuilder().Add("Various Artists", ["Real Curator"]);

        var result = Assemble(Song(albumArtist: "Various Artists"), credits, ignoreList: []);

        Rows(result).Should().Equal(("Real Curator", ArtistType.Curator, 1));
    }

    [Fact]
    public void Tier3_EmitsPrimaryThenFeaturedAsCurator()
    {
        var credits = new CreditCacheBuilder().Add("Bangalter & Falcon feat. X", ["Thomas Bangalter", "DJ Falcon"], ["X"]);

        var result = Assemble(Song(albumArtist: "Bangalter & Falcon feat. X"), credits);

        Rows(result).Should().Equal(
            ("Thomas Bangalter", ArtistType.Curator, 1),
            ("DJ Falcon", ArtistType.Curator, 2),
            ("X", ArtistType.Curator, 3));
    }

    [Fact]
    public void Tier3_ArtistsInTier1_AreSuppressedCaseInsensitively_AndIntraTierDuplicatesDeduped()
    {
        var credits = new CreditCacheBuilder()
            .Add("Main", ["Daft Punk"])
            .Add("Album Artist", [" DAFT PUNK", "Curator One", "curator one "], ["Curator One", "Curator Two", "daft punk"]);

        var result = Assemble(Song(artist: "Main", albumArtist: "Album Artist"), credits);

        Rows(result).Should().Equal(
            ("Daft Punk", ArtistType.MainArtist, 1),
            ("Curator One", ArtistType.Curator, 2),
            ("Curator Two", ArtistType.Curator, 3));
    }

    [Fact]
    public void Tier3_ArtistsOnlyInTier2_AreNotSuppressed()
    {
        var credits = new CreditCacheBuilder()
            .Add("Main", ["Main"], ["Guest"])
            .Add("Album Artist", ["Guest"]);

        var result = Assemble(Song(artist: "Main", albumArtist: "Album Artist"), credits);

        Rows(result).Should().Equal(
            ("Main", ArtistType.MainArtist, 1),
            ("Guest", ArtistType.FeaturedArtist, 2),
            ("Guest", ArtistType.Curator, 3));
    }

    [Fact]
    public void Tier3_SameRawAsArtist_ProducesOnlyTier1Rows()
    {
        var credits = new CreditCacheBuilder().Add("Daft Punk", ["Daft Punk"]);

        var result = Assemble(Song(artist: "Daft Punk", albumArtist: "daft punk"), credits);

        Rows(result).Should().Equal(("Daft Punk", ArtistType.MainArtist, 1));
    }

    [Fact]
    public void Tier3_NullAndWhitespaceEntries_AreSkipped()
    {
        var credits = new CreditCacheBuilder().Add("Album Artist", [null!, " ", "C1"], ["", null!, "C2"]);

        var result = Assemble(Song(albumArtist: "Album Artist"), credits);

        Rows(result).Should().Equal(
            ("C1", ArtistType.Curator, 1),
            ("C2", ArtistType.Curator, 2));
    }

    // ---------------------------------------------------------------------------------------
    // Tier 4: Curator from Album
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void Tier4_EmitsAlbumCuratorsInOrder()
    {
        var albums = new AlbumCacheBuilder().Add("Late Night Tales", "Curator A", "Curator B", "Curator C");

        var result = Assemble(Song(album: "Late Night Tales"), albums: albums);

        Rows(result).Should().Equal(
            ("Curator A", ArtistType.Curator, 1),
            ("Curator B", ArtistType.Curator, 2),
            ("Curator C", ArtistType.Curator, 3));
    }

    [Fact]
    public void Tier4_LookupUsesNormalizedAlbumField()
    {
        var albums = new AlbumCacheBuilder().AddRawKey("late night tales", "Curator A");

        var result = Assemble(Song(album: "  LATE Night Tales "), albums: albums);

        Rows(result).Should().Equal(("Curator A", ArtistType.Curator, 1));
    }

    [Fact]
    public void Tier4_ArtistsInTier1OrTier3_AreSuppressedCaseInsensitively()
    {
        var credits = new CreditCacheBuilder()
            .Add("Main", ["Daft Punk"])
            .Add("Album Artist", ["DJ Falcon"]);
        var albums = new AlbumCacheBuilder().Add("Album", "daft punk", " dj falcon ", "Pete Tong");

        var result = Assemble(Song(artist: "Main", albumArtist: "Album Artist", album: "Album"), credits, albums);

        Rows(result).Should().Equal(
            ("Daft Punk", ArtistType.MainArtist, 1),
            ("DJ Falcon", ArtistType.Curator, 2),
            ("Pete Tong", ArtistType.Curator, 3));
    }

    [Fact]
    public void Tier4_ArtistOnlyInTier2_IsEmittedAgainAsCurator()
    {
        var credits = new CreditCacheBuilder().Add("Main", ["Main"], ["Guest"]);
        var albums = new AlbumCacheBuilder().Add("Album", "GUEST");

        var result = Assemble(Song(artist: "Main", album: "Album"), credits, albums);

        Rows(result).Should().Equal(
            ("Main", ArtistType.MainArtist, 1),
            ("Guest", ArtistType.FeaturedArtist, 2),
            ("GUEST", ArtistType.Curator, 3));
    }

    [Fact]
    public void Tier4_TitleFeaturedOnlyArtist_IsEmittedAgainAsCurator()
    {
        var albums = new AlbumCacheBuilder().Add("Album", "Title Guest");

        var result = Assemble(Song(album: "Album"), albums: albums, title: Title(featured: ["Title Guest"]));

        Rows(result).Should().Equal(
            ("Title Guest", ArtistType.FeaturedArtist, 1),
            ("Title Guest", ArtistType.Curator, 2));
    }

    [Fact]
    public void Tier4_IntraTierDuplicates_AreDedupedKeepingFirstCasing()
    {
        var albums = new AlbumCacheBuilder().Add("Album", "Curator A", "curator a ", "CURATOR A");

        var result = Assemble(Song(album: "Album"), albums: albums);

        Rows(result).Should().Equal(("Curator A", ArtistType.Curator, 1));
    }

    [Fact]
    public void Tier4_IsStillLookedUpWhenAlbumArtistIsVariousArtists()
    {
        var albums = new AlbumCacheBuilder().Add("Comp", "Real Curator");

        var result = Assemble(Song(albumArtist: "Various Artists", album: "Comp"), albums: albums);

        Rows(result).Should().Equal(("Real Curator", ArtistType.Curator, 1));
    }

    [Fact]
    public void Tier4_NullAndWhitespaceEntries_AreSkipped()
    {
        var albums = new AlbumCacheBuilder().Add("Album", null!, "  ", "Curator", "");

        var result = Assemble(Song(album: "Album"), albums: albums);

        Rows(result).Should().Equal(("Curator", ArtistType.Curator, 1));
    }

    // ---------------------------------------------------------------------------------------
    // Tier 5: Composer
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void Tier5_MainArtistWhoIsAlsoComposer_AppearsTwice()
    {
        var credits = new CreditCacheBuilder().Add("Daft Punk", ["Daft Punk"]);

        var result = Assemble(Song(artist: "Daft Punk", composer: "Daft Punk"), credits);

        Rows(result).Should().Equal(
            ("Daft Punk", ArtistType.MainArtist, 1),
            ("Daft Punk", ArtistType.Composer, 2));
    }

    [Fact]
    public void Tier5_EmitsPrimaryThenFeaturedAndDedupesWithinTier()
    {
        var credits = new CreditCacheBuilder().Add("Composers", ["Writer A", "writer a ", "Writer B"], ["WRITER B", "Writer C"]);

        var result = Assemble(Song(composer: "Composers"), credits);

        Rows(result).Should().Equal(
            ("Writer A", ArtistType.Composer, 1),
            ("Writer B", ArtistType.Composer, 2),
            ("Writer C", ArtistType.Composer, 3));
    }

    [Fact]
    public void Tier5_DoesNotSuppressArtistsFromAnyEarlierTier()
    {
        var credits = new CreditCacheBuilder()
            .Add("Main", ["Main"], ["Guest"])
            .Add("Album Artist", ["Curator3"])
            .Add("Composers", ["Main", "Guest", "Curator3", "Curator4"]);
        var albums = new AlbumCacheBuilder().Add("Album", "Curator4");

        var result = Assemble(Song(artist: "Main", albumArtist: "Album Artist", album: "Album", composer: "Composers"), credits, albums);

        Rows(result).Should().Equal(
            ("Main", ArtistType.MainArtist, 1),
            ("Guest", ArtistType.FeaturedArtist, 2),
            ("Curator3", ArtistType.Curator, 3),
            ("Curator4", ArtistType.Curator, 4),
            ("Main", ArtistType.Composer, 5),
            ("Guest", ArtistType.Composer, 6),
            ("Curator3", ArtistType.Composer, 7),
            ("Curator4", ArtistType.Composer, 8));
    }

    [Fact]
    public void Tier5_NullAndWhitespaceEntries_AreSkipped()
    {
        var credits = new CreditCacheBuilder().Add("Composers", [null!, "W1", " "], ["", null!, "W2"]);

        var result = Assemble(Song(composer: "Composers"), credits);

        Rows(result).Should().Equal(
            ("W1", ArtistType.Composer, 1),
            ("W2", ArtistType.Composer, 2));
    }

    // ---------------------------------------------------------------------------------------
    // Tier 6: Remixer
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void Tier6_SelfRemix_MainArtistAppearsAgainAsRemixer()
    {
        var credits = new CreditCacheBuilder().Add("Daft Punk", ["Daft Punk"]);

        var result = Assemble(Song(artist: "Daft Punk"), credits, title: Title(remixers: ["Daft Punk"]));

        Rows(result).Should().Equal(
            ("Daft Punk", ArtistType.MainArtist, 1),
            ("Daft Punk", ArtistType.Remixer, 2));
    }

    [Fact]
    public void Tier6_EmitsRemixersInOrderAndDedupesWithinTier()
    {
        var title = Title(remixers: ["Remixer A", " remixer a", "Remixer B", null!, "  ", "REMIXER B"]);

        var result = Assemble(Song(), title: title);

        Rows(result).Should().Equal(
            ("Remixer A", ArtistType.Remixer, 1),
            ("Remixer B", ArtistType.Remixer, 2));
    }

    [Fact]
    public void Tier6_DoesNotSuppressArtistsFromAnyEarlierTier()
    {
        var credits = new CreditCacheBuilder()
            .Add("Main", ["Main"], ["Guest"])
            .Add("Composer", ["Writer"]);
        var albums = new AlbumCacheBuilder().Add("Album", "Curator");
        var title = Title(remixers: ["Main", "Guest", "Curator", "Writer"]);

        var result = Assemble(Song(artist: "Main", album: "Album", composer: "Composer"), credits, albums, title);

        Rows(result).Should().Equal(
            ("Main", ArtistType.MainArtist, 1),
            ("Guest", ArtistType.FeaturedArtist, 2),
            ("Curator", ArtistType.Curator, 3),
            ("Writer", ArtistType.Composer, 4),
            ("Main", ArtistType.Remixer, 5),
            ("Guest", ArtistType.Remixer, 6),
            ("Curator", ArtistType.Remixer, 7),
            ("Writer", ArtistType.Remixer, 8));
    }

    // ---------------------------------------------------------------------------------------
    // Ranks and row fields: full six-tier scenario
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void FullSixTierScenario_EmitsExactSequenceWithContiguousRanksAndRowFields()
    {
        var song = new ClementineSong(
            Filename: "/music/Comp X/01 - One More Time.mp3",
            Title: "One More Time (Pete Tong Remix)",
            Artist: "Daft Punk feat. Romanthony",
            AlbumArtist: "Thomas Bangalter",
            Album: "Discovery Mix",
            Composer: "Bangalter / Homem-Christo");
        var path = new ParsedSongPath("file:///music/Comp%20X/01%20-%20One%20More%20Time.mp3", "/music/Comp X", true);

        var credits = new CreditCacheBuilder()
            .Add("Daft Punk feat. Romanthony", ["Daft Punk"], ["Romanthony"])
            .Add("Thomas Bangalter", ["Thomas Bangalter", "daft punk"], ["DJ Falcon"])
            .Add("Bangalter / Homem-Christo", ["Thomas Bangalter", "Guy-Manuel de Homem-Christo"]);
        var albums = new AlbumCacheBuilder().Add("Discovery Mix", "DJ Falcon", "Romanthony", "Pete Tong");
        var title = Title(featured: ["romanthony", "Todd Edwards"], remixers: ["Daft Punk", "Pete Tong"]);

        var result = Assemble(song, credits, albums, title, path: path);

        Rows(result).Should().Equal(
            ("Daft Punk", ArtistType.MainArtist, 1),
            ("Romanthony", ArtistType.FeaturedArtist, 2),
            ("Todd Edwards", ArtistType.FeaturedArtist, 3),
            ("Thomas Bangalter", ArtistType.Curator, 4),
            ("DJ Falcon", ArtistType.Curator, 5),
            ("Romanthony", ArtistType.Curator, 6),
            ("Pete Tong", ArtistType.Curator, 7),
            ("Thomas Bangalter", ArtistType.Composer, 8),
            ("Guy-Manuel de Homem-Christo", ArtistType.Composer, 9),
            ("Daft Punk", ArtistType.Remixer, 10),
            ("Pete Tong", ArtistType.Remixer, 11));

        result.Should().AllSatisfy(row =>
        {
            row.Title.Should().Be("One More Time (Pete Tong Remix)");
            row.FilePath.Should().Be("file:///music/Comp%20X/01%20-%20One%20More%20Time.mp3");
            row.DirectoryPath.Should().Be("/music/Comp X");
            row.Album.Should().Be("Discovery Mix");
            row.IsCollection.Should().BeTrue();
        });

        result[0].Should().Be(new SongArtistConnection(
            "One More Time (Pete Tong Remix)",
            "file:///music/Comp%20X/01%20-%20One%20More%20Time.mp3",
            "/music/Comp X",
            "Discovery Mix",
            true,
            "Daft Punk",
            1,
            ArtistType.MainArtist));
    }

    [Fact]
    public void RowFields_FilePathComesFromParsedPathNotSongFilename_AndIsCollectionFalsePropagates()
    {
        var credits = new CreditCacheBuilder().Add("A", ["A"]);
        var path = new ParsedSongPath("file:///raw/a%20b.mp3", "/raw", false);

        var result = Assemble(Song(artist: "A", title: "T", album: "Alb", filename: "/decoded/a b.mp3"), credits, path: path);

        result.Should().ContainSingle().Which.Should().Be(
            new SongArtistConnection("T", "file:///raw/a%20b.mp3", "/raw", "Alb", false, "A", 1, ArtistType.MainArtist));
    }

    [Fact]
    public void Ranks_AreContiguousWhenEarlierTiersAreEmpty()
    {
        var credits = new CreditCacheBuilder().Add("Composer", ["Writer"]);

        var result = Assemble(Song(composer: "Composer"), credits, title: Title(remixers: ["Remixer"]));

        Rows(result).Should().Equal(
            ("Writer", ArtistType.Composer, 1),
            ("Remixer", ArtistType.Remixer, 2));
    }

    // ---------------------------------------------------------------------------------------
    // Edge cases
    // ---------------------------------------------------------------------------------------

    [Fact]
    public void AllTagsEmpty_ReturnsEmptyList()
    {
        var result = Assemble(Song(artist: "", albumArtist: "", album: "", composer: ""), title: TitleExtractionResult.Empty);

        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public void AllTagsEmpty_WithCacheEntriesKeyedByEmptyString_NeverHitsThem()
    {
        var credits = new CreditCacheBuilder().AddRawKey("", ["Ghost Primary"], ["Ghost Featured"]);
        var albums = new AlbumCacheBuilder().AddRawKey("", "Ghost Curator");

        var result = Assemble(Song(artist: "", albumArtist: "", album: "", composer: ""), credits, albums, ignoreList: []);

        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void BlankArtist_DoesNotLookUpEmptyKey(string blank)
    {
        var credits = new CreditCacheBuilder().AddRawKey("", ["Ghost"], ["Ghost Featured"]);

        var result = Assemble(Song(artist: blank), credits);

        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void BlankAlbumArtist_DoesNotLookUpEmptyKey_EvenWithEmptyIgnoreList(string blank)
    {
        var credits = new CreditCacheBuilder().AddRawKey("", ["Ghost"], ["Ghost Featured"]);

        var result = Assemble(Song(albumArtist: blank), credits, ignoreList: []);

        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void BlankAlbum_DoesNotLookUpEmptyKey(string blank)
    {
        var albums = new AlbumCacheBuilder().AddRawKey("", "Ghost Curator");

        var result = Assemble(Song(album: blank), albums: albums);

        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void BlankComposer_DoesNotLookUpEmptyKey(string blank)
    {
        var credits = new CreditCacheBuilder().AddRawKey("", ["Ghost"], ["Ghost Featured"]);

        var result = Assemble(Song(composer: blank), credits);

        result.Should().BeEmpty();
    }

    [Fact]
    public void FullCacheMiss_ReturnsEmptyList()
    {
        var credits = new CreditCacheBuilder().Add("Someone Else", ["Someone Else"]);
        var albums = new AlbumCacheBuilder().Add("Other Album", "Other Curator");

        var result = Assemble(
            Song(artist: "Daft Punk", albumArtist: "Thomas Bangalter", album: "Discovery", composer: "Bangalter"),
            credits,
            albums,
            TitleExtractionResult.Empty);

        result.Should().BeEmpty();
    }

    [Fact]
    public void WhitespaceOnlyEntriesEverywhere_AreSkippedAndYieldEmptyList()
    {
        var credits = new CreditCacheBuilder()
            .Add("Main", [" ", ""], ["\t"])
            .Add("Album Artist", ["  "], [""])
            .Add("Composer", [" "], ["   "]);
        var albums = new AlbumCacheBuilder().Add("Album", " ", "");
        var title = Title(featured: [" "], remixers: ["\t", ""]);

        var result = Assemble(Song(artist: "Main", albumArtist: "Album Artist", album: "Album", composer: "Composer"), credits, albums, title);

        result.Should().BeEmpty();
    }

    [Fact]
    public void UncachedAmpersandCredit_IsNotSplitAndEmitsNothing()
    {
        var credits = new CreditCacheBuilder()
            .Add("A", ["A"])
            .Add("B", ["B"]);

        var result = Assemble(Song(artist: "A & B", albumArtist: "A & B", composer: "A & B"), credits);

        result.Should().BeEmpty();
    }

    [Fact]
    public void UncachedFeatCredit_IsNotSplitAndEmitsNothing()
    {
        var credits = new CreditCacheBuilder()
            .Add("A", ["A"])
            .Add("B", ["B"]);

        var result = Assemble(Song(artist: "A feat. B"), credits);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Assemble_DoesNotMutateInputCaches()
    {
        var credits = new CreditCacheBuilder().Add("Main", ["Main"], ["Guest"]);
        var albums = new AlbumCacheBuilder().Add("Album", "Curator");

        _ = Assemble(Song(artist: "Main", album: "Album"), credits, albums);

        credits.Cache.Should().HaveCount(1);
        credits.Cache["main"].PrimaryArtists.Should().Equal("Main");
        credits.Cache["main"].FeaturedArtists.Should().Equal("Guest");
        albums.Cache.Should().HaveCount(1);
        albums.Cache["album"].Curators.Should().Equal("Curator");
    }
}
