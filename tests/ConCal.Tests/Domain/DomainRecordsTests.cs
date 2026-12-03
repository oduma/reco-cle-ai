using ConCal.Domain;

namespace ConCal.Tests.Domain;

public sealed class DomainRecordsTests
{
    // ---- ClementineSong ----

    private static ClementineSong NewSong() =>
        new("/music/a.flac", "Title", "Artist", "Album Artist", "Album", "Composer");

    [Fact]
    public void ClementineSong_Construction_ExposesAllPositionalValues()
    {
        var song = NewSong();

        song.Filename.Should().Be("/music/a.flac");
        song.Title.Should().Be("Title");
        song.Artist.Should().Be("Artist");
        song.AlbumArtist.Should().Be("Album Artist");
        song.Album.Should().Be("Album");
        song.Composer.Should().Be("Composer");
    }

    [Fact]
    public void ClementineSong_SameValues_AreEqual()
    {
        var a = NewSong();
        var b = NewSong();

        a.Should().Be(b);
        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Fact]
    public void ClementineSong_With_ProducesModifiedCopyAndLeavesOriginalUntouched()
    {
        var original = NewSong();

        var changed = original with { Title = "Other" };

        changed.Title.Should().Be("Other");
        changed.Filename.Should().Be(original.Filename);
        original.Title.Should().Be("Title");
        changed.Should().NotBe(original);
    }

    // ---- SongArtistConnection ----

    private static SongArtistConnection NewConnection() =>
        new("Song", "/music/dir/song.mp3", "/music/dir", "Album", true, "Artist", 2, ArtistType.FeaturedArtist);

    [Fact]
    public void SongArtistConnection_Construction_ExposesAllPositionalValues()
    {
        var c = NewConnection();

        c.Title.Should().Be("Song");
        c.FilePath.Should().Be("/music/dir/song.mp3");
        c.DirectoryPath.Should().Be("/music/dir");
        c.Album.Should().Be("Album");
        c.IsCollection.Should().BeTrue();
        c.ArtistName.Should().Be("Artist");
        c.ArtistRankOrder.Should().Be(2);
        c.ArtistType.Should().Be(ArtistType.FeaturedArtist);
    }

    [Fact]
    public void SongArtistConnection_SameValues_AreEqual()
    {
        NewConnection().Should().Be(NewConnection());
        NewConnection().GetHashCode().Should().Be(NewConnection().GetHashCode());
    }

    [Fact]
    public void SongArtistConnection_With_ChangesOnlyTheTargetedField()
    {
        var original = NewConnection();

        var changed = original with { ArtistType = ArtistType.Remixer, ArtistRankOrder = 0 };

        changed.ArtistType.Should().Be(ArtistType.Remixer);
        changed.ArtistRankOrder.Should().Be(0);
        changed.Should().NotBe(original);
        (changed with { ArtistType = ArtistType.FeaturedArtist, ArtistRankOrder = 2 }).Should().Be(original);
    }

    // ---- CreditDecomposition ----

    [Fact]
    public void CreditDecomposition_Construction_ExposesAllPositionalValues()
    {
        IReadOnlyList<string> primary = ["A", "B"];
        IReadOnlyList<string> featured = ["C"];

        var d = new CreditDecomposition("a & b feat. c", "A & B feat. C", primary, featured);

        d.CreditKey.Should().Be("a & b feat. c");
        d.RawCredit.Should().Be("A & B feat. C");
        d.PrimaryArtists.Should().BeSameAs(primary);
        d.FeaturedArtists.Should().BeSameAs(featured);
    }

    [Fact]
    public void CreditDecomposition_SameScalarsAndSameListInstances_AreEqual()
    {
        IReadOnlyList<string> primary = ["A"];
        IReadOnlyList<string> featured = [];

        var a = new CreditDecomposition("k", "K", primary, featured);
        var b = new CreditDecomposition("k", "K", primary, featured);

        a.Should().Be(b);
        (a with { RawCredit = "Other" }).Should().NotBe(a);
    }

    [Fact]
    public void CreditDecomposition_DistinctButIdenticalLists_UseReferenceEquality()
    {
        var a = new CreditDecomposition("k", "K", ["A"], []);
        var b = new CreditDecomposition("k", "K", ["A"], []);

        a.Equals(b).Should().BeFalse("list-typed record members compare by reference, as accepted by the spec");
    }

    // ---- AlbumCuratorResult ----

    [Fact]
    public void AlbumCuratorResult_Construction_ExposesAllPositionalValues()
    {
        IReadOnlyList<string> curators = ["DJ Curator"];

        var r = new AlbumCuratorResult("ministry of sound", "Ministry of Sound", curators);

        r.AlbumKey.Should().Be("ministry of sound");
        r.RawAlbum.Should().Be("Ministry of Sound");
        r.Curators.Should().BeSameAs(curators);
    }

    [Fact]
    public void AlbumCuratorResult_ValueSemanticsAndWith()
    {
        IReadOnlyList<string> curators = [];
        var a = new AlbumCuratorResult("k", "K", curators);

        a.Should().Be(new AlbumCuratorResult("k", "K", curators));

        var changed = a with { AlbumKey = "other" };
        changed.AlbumKey.Should().Be("other");
        changed.Curators.Should().BeSameAs(curators);
        changed.Should().NotBe(a);
    }

    // ---- TitleExtractionResult ----

    [Fact]
    public void TitleExtractionResult_Construction_ExposesAllPositionalValues()
    {
        IReadOnlyList<string> featured = ["F"];
        IReadOnlyList<string> remixers = ["R"];

        var r = new TitleExtractionResult(featured, remixers);

        r.FeaturedArtists.Should().BeSameAs(featured);
        r.Remixers.Should().BeSameAs(remixers);
    }

    [Fact]
    public void TitleExtractionResult_Empty_HasEmptyNonNullLists()
    {
        var empty = TitleExtractionResult.Empty;

        empty.Should().NotBeNull();
        empty.FeaturedArtists.Should().NotBeNull().And.BeEmpty();
        empty.Remixers.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void TitleExtractionResult_Empty_IsSingleton()
    {
        TitleExtractionResult.Empty.Should().BeSameAs(TitleExtractionResult.Empty);
    }

    [Fact]
    public void TitleExtractionResult_With_DoesNotMutateEmpty()
    {
        IReadOnlyList<string> remixers = ["R"];

        var changed = TitleExtractionResult.Empty with { Remixers = remixers };

        changed.Remixers.Should().BeSameAs(remixers);
        changed.FeaturedArtists.Should().BeSameAs(TitleExtractionResult.Empty.FeaturedArtists);
        TitleExtractionResult.Empty.Remixers.Should().BeEmpty();
        changed.Should().NotBe(TitleExtractionResult.Empty);
    }

    // ---- ArtistType ----

    [Fact]
    public void ArtistType_DefinesExactlyTheFrozenMembersInOrder()
    {
        Enum.GetValues<ArtistType>().Should().Equal(
            ArtistType.MainArtist,
            ArtistType.FeaturedArtist,
            ArtistType.Curator,
            ArtistType.Composer,
            ArtistType.Remixer);
    }

    // ---- Shape guards (frozen public contract) ----

    [Theory]
    [InlineData(typeof(ClementineSong))]
    [InlineData(typeof(SongArtistConnection))]
    [InlineData(typeof(CreditDecomposition))]
    [InlineData(typeof(AlbumCuratorResult))]
    [InlineData(typeof(TitleExtractionResult))]
    public void DomainRecords_ArePublicSealedTypesInDomainNamespace(Type type)
    {
        type.IsPublic.Should().BeTrue();
        type.IsSealed.Should().BeTrue();
        type.Namespace.Should().Be("ConCal.Domain");
    }
}
