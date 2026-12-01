using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations):
//   public sealed class TrackIdentity : ValueObject
//   {
//       public static TrackIdentity Create(string? title, string? artist, string? album = null);
//       public string  Title            { get; } // trimmed; null/empty/whitespace -> DomainException
//       public string  Artist           { get; } // trimmed; null/empty/whitespace -> DomainException
//       public string? Album            { get; } // trimmed; null/empty/whitespace -> null
//       public string  NormalizedTitle  { get; } // TrackMatchingPolicy.Normalize(Title)
//       public string  NormalizedArtist { get; } // TrackMatchingPolicy.Normalize(Artist)
//       public string  CacheKey         { get; } // $"{NormalizedArtist}||{NormalizedTitle}"
//   }
//   Equality components: Title, Artist, Album (trimmed values).
public class TrackIdentityTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Create_BlankTitle_ThrowsDomainException(string? title)
    {
        Action act = () => TrackIdentity.Create(title, "The Beatles");

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Create_BlankArtist_ThrowsDomainException(string? artist)
    {
        Action act = () => TrackIdentity.Create("Hey Jude", artist);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_TrimsTitleAndArtist()
    {
        var track = TrackIdentity.Create("  Hey Jude  ", "\tThe Beatles \n");

        track.Title.Should().Be("Hey Jude");
        track.Artist.Should().Be("The Beatles");
    }

    [Fact]
    public void Create_WithoutAlbum_AlbumIsNull()
    {
        var track = TrackIdentity.Create("Hey Jude", "The Beatles");

        track.Album.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankAlbum_NormalizesToNull(string? album)
    {
        var track = TrackIdentity.Create("Hey Jude", "The Beatles", album);

        track.Album.Should().BeNull();
    }

    [Fact]
    public void Create_WithAlbum_KeepsTrimmedAlbum()
    {
        var track = TrackIdentity.Create("Hey Jude", "The Beatles", "  Past Masters  ");

        track.Album.Should().Be("Past Masters");
    }

    [Fact]
    public void NormalizedTitleAndArtist_LowercaseAndStripPunctuation()
    {
        var track = TrackIdentity.Create("Don't Stop Me Now!", "AC/DC");

        track.NormalizedTitle.Should().Be("don t stop me now");
        track.NormalizedArtist.Should().Be("ac dc");
    }

    [Fact]
    public void NormalizedFields_CollapseInnerWhitespace()
    {
        var track = TrackIdentity.Create("Hey    Jude (Remastered)", "Guns N' Roses");

        track.NormalizedTitle.Should().Be("hey jude remastered");
        track.NormalizedArtist.Should().Be("guns n roses");
    }

    [Fact]
    public void CacheKey_IsNormalizedArtistThenNormalizedTitle()
    {
        var track = TrackIdentity.Create("Hey Jude!", "The BEATLES");

        track.CacheKey.Should().Be("the beatles||hey jude");
    }

    [Fact]
    public void CacheKey_IgnoresAlbum()
    {
        var withAlbum = TrackIdentity.Create("Hey Jude", "The Beatles", "Past Masters");
        var withoutAlbum = TrackIdentity.Create("Hey Jude", "The Beatles");

        withAlbum.CacheKey.Should().Be(withoutAlbum.CacheKey);
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        var a = TrackIdentity.Create("Hey Jude", "The Beatles", "Past Masters");
        var b = TrackIdentity.Create("  Hey Jude ", " The Beatles", "Past Masters  ");

        a.Should().Be(b);
        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentAlbum_AreNotEqual()
    {
        var a = TrackIdentity.Create("Hey Jude", "The Beatles", "Past Masters");
        var b = TrackIdentity.Create("Hey Jude", "The Beatles", "1");

        a.Should().NotBe(b);
        (a != b).Should().BeTrue();
    }

    [Fact]
    public void Equality_AlbumVersusNoAlbum_AreNotEqual()
    {
        var a = TrackIdentity.Create("Hey Jude", "The Beatles", "Past Masters");
        var b = TrackIdentity.Create("Hey Jude", "The Beatles");

        a.Should().NotBe(b);
    }

    [Fact]
    public void Equality_DifferentTitle_AreNotEqual()
    {
        var a = TrackIdentity.Create("Hey Jude", "The Beatles");
        var b = TrackIdentity.Create("Let It Be", "The Beatles");

        a.Should().NotBe(b);
    }

    [Fact]
    public void Equality_DifferentArtist_AreNotEqual()
    {
        var a = TrackIdentity.Create("Yesterday", "The Beatles");
        var b = TrackIdentity.Create("Yesterday", "Ray Charles");

        a.Should().NotBe(b);
    }
}
