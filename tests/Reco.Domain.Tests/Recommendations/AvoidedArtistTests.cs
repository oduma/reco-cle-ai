using Reco.Domain.Common;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations):
//   public sealed class AvoidedArtist : ValueObject
//   {
//       public static AvoidedArtist Create(string? name); // trimmed; null/empty/whitespace -> DomainException
//       public string Name { get; }                       // trimmed, original casing preserved
//       // null/whitespace -> false; otherwise trims input and compares OrdinalIgnoreCase to Name.
//       public bool Matches(string? artist);
//   }
//   Equality is case-insensitive on Name (equal values -> equal hash codes).
public class AvoidedArtistTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public void Create_Blank_ThrowsDomainException(string? name)
    {
        Action act = () => AvoidedArtist.Create(name);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_TrimsNameAndPreservesCasing()
    {
        AvoidedArtist.Create("  Radiohead \t").Name.Should().Be("Radiohead");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Matches_NullOrWhitespace_ReturnsFalse(string? artist)
    {
        AvoidedArtist.Create("Radiohead").Matches(artist).Should().BeFalse();
    }

    [Theory]
    [InlineData("Radiohead")]
    [InlineData("radiohead")]
    [InlineData("RADIOHEAD")]
    [InlineData("  Radiohead  ")]
    [InlineData("\trAdIoHeAd\n")]
    public void Matches_PaddedOrCaseVariant_ReturnsTrue(string artist)
    {
        AvoidedArtist.Create("Radiohead").Matches(artist).Should().BeTrue();
    }

    [Theory]
    [InlineData("Radio")]
    [InlineData("Radiohead Tribute Band")]
    [InlineData("Thom Yorke")]
    public void Matches_DifferentArtist_ReturnsFalse(string artist)
    {
        AvoidedArtist.Create("Radiohead").Matches(artist).Should().BeFalse();
    }

    [Fact]
    public void Equality_IsCaseInsensitive()
    {
        var a = AvoidedArtist.Create("Radiohead");
        var b = AvoidedArtist.Create("  RADIOHEAD ");

        a.Should().Be(b);
        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentName_AreNotEqual()
    {
        (AvoidedArtist.Create("Radiohead") != AvoidedArtist.Create("Muse")).Should().BeTrue();
    }
}
