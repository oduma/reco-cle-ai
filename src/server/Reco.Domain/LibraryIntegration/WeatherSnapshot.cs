using Reco.Domain.Common;

namespace Reco.Domain.LibraryIntegration;

/// <summary>
/// Current weather at the user's location (Open-Meteo), with the wording used in prompts.
/// </summary>
public sealed class WeatherSnapshot : ValueObject
{
    private WeatherSnapshot(double temperatureCelsius, double windspeedKmh, int weatherCode)
    {
        TemperatureCelsius = temperatureCelsius;
        WindspeedKmh = windspeedKmh;
        WeatherCode = weatherCode;
    }

    /// <summary>Gets the temperature in degrees Celsius.</summary>
    public double TemperatureCelsius { get; }

    /// <summary>Gets the wind speed in km/h.</summary>
    public double WindspeedKmh { get; }

    /// <summary>Gets the WMO weather interpretation code.</summary>
    public int WeatherCode { get; }

    /// <summary>
    /// Creates a weather snapshot.
    /// </summary>
    /// <exception cref="DomainException">The temperature is NaN, or the wind speed is negative or NaN.</exception>
    public static WeatherSnapshot Create(double temperatureCelsius, double windspeedKmh, int weatherCode)
    {
        if (double.IsNaN(temperatureCelsius))
        {
            throw new DomainException("Temperature must be a number.");
        }

        return windspeedKmh >= 0
            ? new WeatherSnapshot(temperatureCelsius, windspeedKmh, weatherCode)
            : throw new DomainException($"Wind speed must be non-negative, but was {windspeedKmh}.");
    }

    /// <summary>Describes the temperature band.</summary>
    public string InterpretTemperature()
    {
        var t = TemperatureCelsius;
        return t <= 3 ? "Very Cold"
            : t <= 6 ? "Cold"
            : t <= 10 ? "Chill"
            : t <= 15 ? "Normal"
            : t <= 20 ? "Nice"
            : t <= 28 ? "Warm"
            : t <= 35 ? "Hot"
            : "Burning hot";
    }

    /// <summary>Describes the wind band.</summary>
    public string InterpretWind()
    {
        var w = WindspeedKmh;
        return w <= 15 ? "no wind"
            : w <= 30 ? "a light wind"
            : w <= 50 ? "windy"
            : w <= 100 ? "a strong wind"
            : "a hurricane";
    }

    /// <summary>Describes the WMO weather code.</summary>
    public string InterpretWeatherCode() => WeatherCode switch
    {
        0 => "a clear sky",
        >= 45 and <= 48 => "fog",
        >= 51 and <= 57 => "drizzling",
        (>= 61 and <= 65) or (>= 80 and <= 82) => "raining",
        (>= 71 and <= 75) or (>= 85 and <= 86) => "snowing",
        >= 95 and <= 99 => "a thunderstorm",
        _ => "partly cloudy",
    };

    /// <summary>Builds the weather sentence appended to recommendation prompts (no trailing period).</summary>
    public string ToPromptContext() =>
        $"Outside it is {InterpretWeatherCode()}, there is {InterpretWind()} and as temperature is {InterpretTemperature()}";

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return TemperatureCelsius;
        yield return WindspeedKmh;
        yield return WeatherCode;
    }
}
