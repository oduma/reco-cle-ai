using Reco.Domain.Common;

namespace Reco.Domain.LibraryIntegration;

/// <summary>
/// Where the user is, as resolved from IP geolocation.
/// </summary>
public sealed class GeoLocation : ValueObject
{
    private GeoLocation(string? city, string? country, double latitude, double longitude)
    {
        City = city;
        Country = country;
        Latitude = latitude;
        Longitude = longitude;
        DisplayLabel = (city, country) switch
        {
            (not null, not null) => $"{city}, {country}",
            (not null, null) => city,
            _ => country,
        };
    }

    /// <summary>Gets the sanitised city, or <see langword="null"/> when unknown.</summary>
    public string? City { get; }

    /// <summary>Gets the sanitised country, or <see langword="null"/> when unknown.</summary>
    public string? Country { get; }

    /// <summary>Gets the latitude in degrees, between -90 and 90.</summary>
    public double Latitude { get; }

    /// <summary>Gets the longitude in degrees, between -180 and 180.</summary>
    public double Longitude { get; }

    /// <summary>Gets "City, Country", "City", "Country" or <see langword="null"/>.</summary>
    public string? DisplayLabel { get; }

    /// <summary>Gets the sentence appended to recommendation prompts, or <see langword="null"/> without a label.</summary>
    public string? PromptContext => DisplayLabel is null ? null : $"The user is located in {DisplayLabel}.";

    /// <summary>
    /// Creates a location. Blank or "undefined" city/country parts become <see langword="null"/>.
    /// </summary>
    /// <exception cref="DomainException">A coordinate is out of range or NaN.</exception>
    public static GeoLocation Create(string? city, string? country, double latitude, double longitude)
    {
        if (latitude is not (>= -90.0 and <= 90.0))
        {
            throw new DomainException($"Latitude must be between -90 and 90, but was {latitude}.");
        }

        if (longitude is not (>= -180.0 and <= 180.0))
        {
            throw new DomainException($"Longitude must be between -180 and 180, but was {longitude}.");
        }

        return new GeoLocation(ValidPart(city), ValidPart(country), latitude, longitude);
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return City;
        yield return Country;
        yield return Latitude;
        yield return Longitude;
    }

    private static string? ValidPart(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || string.Equals(trimmed, "undefined", StringComparison.OrdinalIgnoreCase)
            ? null
            : trimmed;
    }
}
