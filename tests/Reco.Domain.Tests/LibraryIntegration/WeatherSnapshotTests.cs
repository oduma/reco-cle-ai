using Reco.Domain.Common;
using Reco.Domain.LibraryIntegration;

namespace Reco.Domain.Tests.LibraryIntegration;

// Contract (Reco.Domain.LibraryIntegration):
//   public sealed class WeatherSnapshot : ValueObject
//   {
//       // temperatureCelsius NaN -> DomainException; windspeedKmh < 0 or NaN -> DomainException.
//       public static WeatherSnapshot Create(double temperatureCelsius, double windspeedKmh, int weatherCode);
//       public double TemperatureCelsius { get; }
//       public double WindspeedKmh       { get; }
//       public int    WeatherCode        { get; }
//
//       // Verbatim ports of src/client/src/app/core/services/geo-weather.service.ts:
//       public string InterpretTemperature(); // <=3 "Very Cold", <=6 "Cold", <=10 "Chill", <=15 "Normal",
//                                             // <=20 "Nice", <=28 "Warm", <=35 "Hot", else "Burning hot"
//       public string InterpretWind();        // <=15 "no wind", <=30 "a light wind", <=50 "windy",
//                                             // <=100 "a strong wind", else "a hurricane"
//       public string InterpretWeatherCode(); // 0 "a clear sky", 1-3 "partly cloudy", 45-48 "fog",
//                                             // 51-57 "drizzling", 61-65 "raining", 71-75 "snowing",
//                                             // 80-82 "raining", 85-86 "snowing", 95-99 "a thunderstorm",
//                                             // anything else "partly cloudy"
//       // $"Outside it is {code}, there is {wind} and as temperature is {temp}"  (no trailing period)
//       public string ToPromptContext();
//   }
//   Equality components: TemperatureCelsius, WindspeedKmh, WeatherCode.
public class WeatherSnapshotTests
{
    [Fact]
    public void Create_RoundTripsProperties()
    {
        var snapshot = WeatherSnapshot.Create(-4.5, 12.3, 61);

        snapshot.TemperatureCelsius.Should().Be(-4.5);
        snapshot.WindspeedKmh.Should().Be(12.3);
        snapshot.WeatherCode.Should().Be(61);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(-100.0)]
    [InlineData(double.NaN)]
    public void Create_NegativeOrNaNWind_ThrowsDomainException(double wind)
    {
        Action act = () => WeatherSnapshot.Create(10, wind, 0);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_NaNTemperature_ThrowsDomainException()
    {
        Action act = () => WeatherSnapshot.Create(double.NaN, 0, 0);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_ZeroWind_IsAccepted()
    {
        WeatherSnapshot.Create(10, 0, 0).WindspeedKmh.Should().Be(0);
    }

    [Theory]
    [InlineData(-30.0, "Very Cold")]
    [InlineData(3.0, "Very Cold")]
    [InlineData(3.1, "Cold")]
    [InlineData(6.0, "Cold")]
    [InlineData(6.1, "Chill")]
    [InlineData(10.0, "Chill")]
    [InlineData(10.1, "Normal")]
    [InlineData(15.0, "Normal")]
    [InlineData(15.1, "Nice")]
    [InlineData(20.0, "Nice")]
    [InlineData(20.1, "Warm")]
    [InlineData(28.0, "Warm")]
    [InlineData(28.1, "Hot")]
    [InlineData(35.0, "Hot")]
    [InlineData(35.1, "Burning hot")]
    public void InterpretTemperature_Bands(double temperature, string expected)
    {
        WeatherSnapshot.Create(temperature, 0, 0).InterpretTemperature().Should().Be(expected);
    }

    [Theory]
    [InlineData(0.0, "no wind")]
    [InlineData(15.0, "no wind")]
    [InlineData(15.1, "a light wind")]
    [InlineData(30.0, "a light wind")]
    [InlineData(30.1, "windy")]
    [InlineData(50.0, "windy")]
    [InlineData(50.1, "a strong wind")]
    [InlineData(100.0, "a strong wind")]
    [InlineData(100.1, "a hurricane")]
    public void InterpretWind_Bands(double wind, string expected)
    {
        WeatherSnapshot.Create(10, wind, 0).InterpretWind().Should().Be(expected);
    }

    [Theory]
    [InlineData(0, "a clear sky")]
    [InlineData(1, "partly cloudy")]
    [InlineData(3, "partly cloudy")]
    [InlineData(45, "fog")]
    [InlineData(48, "fog")]
    [InlineData(51, "drizzling")]
    [InlineData(57, "drizzling")]
    [InlineData(61, "raining")]
    [InlineData(65, "raining")]
    [InlineData(71, "snowing")]
    [InlineData(75, "snowing")]
    [InlineData(80, "raining")]
    [InlineData(82, "raining")]
    [InlineData(85, "snowing")]
    [InlineData(86, "snowing")]
    [InlineData(95, "a thunderstorm")]
    [InlineData(99, "a thunderstorm")]
    // Fallbacks (gaps between bands and out-of-range codes)
    [InlineData(4, "partly cloudy")]
    [InlineData(44, "partly cloudy")]
    [InlineData(49, "partly cloudy")]
    [InlineData(50, "partly cloudy")]
    [InlineData(58, "partly cloudy")]
    [InlineData(60, "partly cloudy")]
    [InlineData(66, "partly cloudy")]
    [InlineData(70, "partly cloudy")]
    [InlineData(76, "partly cloudy")]
    [InlineData(79, "partly cloudy")]
    [InlineData(83, "partly cloudy")]
    [InlineData(84, "partly cloudy")]
    [InlineData(87, "partly cloudy")]
    [InlineData(90, "partly cloudy")]
    [InlineData(94, "partly cloudy")]
    [InlineData(100, "partly cloudy")]
    [InlineData(-1, "partly cloudy")]
    public void InterpretWeatherCode_WmoBands(int code, string expected)
    {
        WeatherSnapshot.Create(10, 0, code).InterpretWeatherCode().Should().Be(expected);
    }

    [Fact]
    public void ToPromptContext_MatchesClientSentenceExactly()
    {
        WeatherSnapshot.Create(12.4, 22.0, 61).ToPromptContext()
            .Should().Be("Outside it is raining, there is a light wind and as temperature is Normal");
    }

    [Fact]
    public void ToPromptContext_ClearHotHurricane()
    {
        WeatherSnapshot.Create(40, 120, 0).ToPromptContext()
            .Should().Be("Outside it is a clear sky, there is a hurricane and as temperature is Burning hot");
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        (WeatherSnapshot.Create(1, 2, 3) == WeatherSnapshot.Create(1, 2, 3)).Should().BeTrue();
        (WeatherSnapshot.Create(1, 2, 3) != WeatherSnapshot.Create(1, 2, 45)).Should().BeTrue();
    }
}
