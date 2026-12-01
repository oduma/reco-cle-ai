using Reco.Domain.Common;
using Reco.Domain.LibraryIntegration;

namespace Reco.Domain.Tests.LibraryIntegration;

// Contract (Reco.Domain.LibraryIntegration):
//   public sealed class GeoLocation : ValueObject
//   {
//       // City/Country sanitised like geo-weather.service.ts validPart(): null, empty, whitespace, or
//       // "undefined" (after trim, any case) -> null; otherwise trimmed.
//       // latitude outside [-90, 90] or NaN -> DomainException; longitude outside [-180, 180] or NaN -> DomainException.
//       public static GeoLocation Create(string? city, string? country, double latitude, double longitude);
//       public string? City      { get; }
//       public string? Country   { get; }
//       public double  Latitude  { get; }
//       public double  Longitude { get; }
//       // "City, Country" | "City" | "Country" | null
//       public string? DisplayLabel  { get; }
//       // DisplayLabel null -> null; else "The user is located in {DisplayLabel}."
//       public string? PromptContext { get; }
//   }
//   Equality components: City, Country, Latitude, Longitude.
public class GeoLocationTests
{
    public static TheoryData<string?, string?> SanitisationCases => new()
    {
        { null, null },
        { "", null },
        { "  ", null },
        { "undefined", null },
        { "UNDEFINED", null },
        { "  Undefined ", null },
        { " Paris ", "Paris" },
        { "Undefinedville", "Undefinedville" },
    };

    [Theory]
    [MemberData(nameof(SanitisationCases))]
    public void Create_SanitisesCity(string? input, string? expected)
    {
        GeoLocation.Create(input, "France", 0, 0).City.Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(SanitisationCases))]
    public void Create_SanitisesCountry(string? input, string? expected)
    {
        GeoLocation.Create("Paris", input, 0, 0).Country.Should().Be(expected);
    }

    [Theory]
    [InlineData(-90.0, -180.0)]
    [InlineData(90.0, 180.0)]
    [InlineData(48.8566, 2.3522)]
    public void Create_CoordinatesInRange_AreAccepted(double lat, double lon)
    {
        var geo = GeoLocation.Create("Paris", "France", lat, lon);

        geo.Latitude.Should().Be(lat);
        geo.Longitude.Should().Be(lon);
    }

    [Theory]
    [InlineData(90.0001)]
    [InlineData(-90.0001)]
    [InlineData(double.NaN)]
    public void Create_LatitudeOutOfRangeOrNaN_ThrowsDomainException(double lat)
    {
        Action act = () => GeoLocation.Create("Paris", "France", lat, 0);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(180.0001)]
    [InlineData(-180.0001)]
    [InlineData(double.NaN)]
    public void Create_LongitudeOutOfRangeOrNaN_ThrowsDomainException(double lon)
    {
        Action act = () => GeoLocation.Create("Paris", "France", 0, lon);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("Paris", "France", "Paris, France")]
    [InlineData("Paris", null, "Paris")]
    [InlineData(null, "France", "France")]
    [InlineData("undefined", " ", null)]
    public void DisplayLabel_CoversAllCombinations(string? city, string? country, string? expected)
    {
        GeoLocation.Create(city, country, 0, 0).DisplayLabel.Should().Be(expected);
    }

    [Fact]
    public void PromptContext_WithLabel_MatchesClientWording()
    {
        GeoLocation.Create(" Paris ", "France", 48.85, 2.35).PromptContext
            .Should().Be("The user is located in Paris, France.");
    }

    [Fact]
    public void PromptContext_WithoutLabel_IsNull()
    {
        GeoLocation.Create(null, "undefined", 48.85, 2.35).PromptContext.Should().BeNull();
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        (GeoLocation.Create("Paris", "France", 1, 2) == GeoLocation.Create(" Paris", "France ", 1, 2))
            .Should().BeTrue();
        (GeoLocation.Create("Paris", "France", 1, 2) != GeoLocation.Create("Paris", "France", 1, 3))
            .Should().BeTrue();
    }
}
