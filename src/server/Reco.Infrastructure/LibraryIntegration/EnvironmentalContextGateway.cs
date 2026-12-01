using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Domain.Common;
using Reco.Domain.LibraryIntegration;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Backend proxy for IP geolocation (<c>geo.kamero.ai</c>) and current weather (Open-Meteo),
/// replacing the browser-side calls (Phase 3C #4, FR-2.1 / FR-2.2).
/// </summary>
/// <remarks>
/// Graceful degradation: non-2xx responses, transport failures, internal timeouts, malformed or
/// unusable payloads and Domain rejections all yield <see langword="null"/> with a warning; only
/// caller cancellation propagates.
/// Security: log lines carry the operation and the status code or exception type only — never
/// response bodies, exception messages or coordinates.
/// </remarks>
internal sealed class EnvironmentalContextGateway(
    HttpClient httpClient,
    ILogger<EnvironmentalContextGateway> logger) : IEnvironmentalContextGateway
{
    internal const string GeoUrl = "https://geo.kamero.ai/api/geo";

    public Task<GeoLocation?> GetLocationAsync(CancellationToken cancellationToken = default) =>
        FetchAsync(GeoUrl, ParseLocation, "Geo", cancellationToken);

    public Task<WeatherSnapshot?> GetCurrentWeatherAsync(GeoLocation location, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(location);

        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"https://api.open-meteo.com/v1/forecast?latitude={location.Latitude}&longitude={location.Longitude}&current_weather=true");

        return FetchAsync(url, ParseWeather, "Weather", cancellationToken);
    }

    private async Task<T?> FetchAsync<T>(
        string url,
        Func<JsonElement, T?> parse,
        string operation,
        CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("[EnvContext/{Op}] HTTP {Status}", operation, (int)response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            var result = parse(json);
            if (result is null)
            {
                logger.LogWarning("[EnvContext/{Op}] Response payload was unusable", operation);
            }

            return result;
        }
        catch (HttpRequestException ex)
        {
            return LogFailure<T>(operation, ex);
        }
        catch (JsonException ex)
        {
            return LogFailure<T>(operation, ex);
        }
        catch (DomainException ex)
        {
            return LogFailure<T>(operation, ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient timeout; caller cancellation is not caught and propagates.
            return LogFailure<T>(operation, ex);
        }
    }

    private T? LogFailure<T>(string operation, Exception ex)
        where T : class
    {
        // The exception itself is not logged: its message may carry coordinates or payload fragments.
        logger.LogWarning("[EnvContext/{Op}] Request failed: {ExceptionType}", operation, ex.GetType().Name);
        return null;
    }

    private static GeoLocation? ParseLocation(JsonElement json)
    {
        if (!TryReadCoordinate(json, "latitude", out var latitude)
            || !TryReadCoordinate(json, "longitude", out var longitude))
        {
            return null;
        }

        return GeoLocation.Create(ReadOptionalString(json, "city"), ReadOptionalString(json, "country"), latitude, longitude);
    }

    private static WeatherSnapshot? ParseWeather(JsonElement json)
    {
        if (!TryGetObjectProperty(json, "current_weather", out var current)
            || !TryReadDouble(current, "temperature", out var temperature)
            || !TryReadDouble(current, "windspeed", out var windspeed)
            || !TryReadInt32(current, "weathercode", out var weatherCode))
        {
            return null;
        }

        return WeatherSnapshot.Create(temperature, windspeed, weatherCode);
    }

    /// <summary>Reads a coordinate sent either as a JSON number or as an invariant-culture numeric string.</summary>
    private static bool TryReadCoordinate(JsonElement json, string name, out double value)
    {
        value = 0;
        if (!TryGetObjectProperty(json, name, out var element))
        {
            return false;
        }

        var parsed = element.ValueKind switch
        {
            JsonValueKind.Number => element.TryGetDouble(out value),
            JsonValueKind.String => double.TryParse(element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value),
            _ => false,
        };

        // "NaN", "Infinity" and overflowing values such as 1e400 parse successfully but are unusable.
        return parsed && double.IsFinite(value);
    }

    private static bool TryReadDouble(JsonElement json, string name, out double value)
    {
        value = 0;
        return TryGetObjectProperty(json, name, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetDouble(out value)
            && double.IsFinite(value);
    }

    private static bool TryReadInt32(JsonElement json, string name, out int value)
    {
        value = 0;
        return TryGetObjectProperty(json, name, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out value);
    }

    private static string? ReadOptionalString(JsonElement json, string name) =>
        TryGetObjectProperty(json, name, out var element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;

    private static bool TryGetObjectProperty(JsonElement element, string name, out JsonElement value)
    {
        value = default;
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value);
    }
}
