using ConCal.Domain;

namespace ConCal.Tests.Domain;

public sealed class ArtistTypeExtensionsTests
{
    public static TheoryData<ArtistType, string> CanonicalMappings => new()
    {
        { ArtistType.MainArtist, "main artist" },
        { ArtistType.FeaturedArtist, "featured artist" },
        { ArtistType.Curator, "curator" },
        { ArtistType.Composer, "composer" },
        { ArtistType.Remixer, "remixer" },
    };

    [Fact]
    public void CanonicalMappings_CoverEveryDefinedEnumValue()
    {
        var covered = CanonicalMappings.Select(row => (ArtistType)row[0]);

        covered.Should().BeEquivalentTo(Enum.GetValues<ArtistType>());
    }

    [Theory]
    [MemberData(nameof(CanonicalMappings))]
    public void ToDatabaseValue_ReturnsExactCanonicalString(ArtistType type, string expected)
    {
        type.ToDatabaseValue().Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(CanonicalMappings))]
    public void ParseDatabaseValue_ReturnsEnumForExactCanonicalString(ArtistType expected, string value)
    {
        ArtistTypeExtensions.ParseDatabaseValue(value).Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(CanonicalMappings))]
    public void ParseDatabaseValue_RoundTripsToDatabaseValue(ArtistType type, string _)
    {
        ArtistTypeExtensions.ParseDatabaseValue(type.ToDatabaseValue()).Should().Be(type);
    }

    [Fact]
    public void ToDatabaseValue_UndefinedEnumValue_ThrowsArgumentOutOfRangeException()
    {
        var undefined = (ArtistType)99;

        var act = () => undefined.ToDatabaseValue();

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData("Main Artist")]
    [InlineData("main_artist")]
    [InlineData("")]
    [InlineData(" curator")]
    [InlineData("curator ")]
    [InlineData("REMIXER")]
    [InlineData("unknown")]
    public void ParseDatabaseValue_NonCanonicalString_ThrowsArgumentExceptionNamingTheValue(string value)
    {
        var act = () => ArtistTypeExtensions.ParseDatabaseValue(value);

        var thrown = act.Should().Throw<ArgumentException>().Which;
        thrown.Should().NotBeOfType<ArgumentNullException>();
        thrown.Should().NotBeOfType<ArgumentOutOfRangeException>();
        thrown.Message.Should().Contain($"'{value}'");
    }

    [Fact]
    public void ParseDatabaseValue_Null_ThrowsArgumentNullException()
    {
        var act = () => ArtistTypeExtensions.ParseDatabaseValue(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
