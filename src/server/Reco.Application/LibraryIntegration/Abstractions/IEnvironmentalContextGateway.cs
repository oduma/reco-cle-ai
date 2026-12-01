using Reco.Domain.LibraryIntegration;

namespace Reco.Application.LibraryIntegration.Abstractions;

/// <summary>
/// Backend proxy for IP geolocation and current weather (Open-Meteo), replacing the browser-side
/// calls that fail on CORS. Implemented and consumed by Phase 3C (#4).
/// </summary>
/// <remarks>
/// Graceful degradation: provider failures, timeouts and unusable payloads yield
/// <see langword="null"/>, never an exception (except on cancellation), so a missing context never
/// blocks a recommendation.
/// </remarks>
public interface IEnvironmentalContextGateway
{
    /// <summary>
    /// Resolves the location of the host's public IP address, or <see langword="null"/> when unavailable.
    /// Phase 3C (#4).
    /// </summary>
    Task<GeoLocation?> GetLocationAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the current weather at <paramref name="location"/>'s coordinates, or
    /// <see langword="null"/> when unavailable. Phase 3C (#4).
    /// </summary>
    Task<WeatherSnapshot?> GetCurrentWeatherAsync(GeoLocation location, CancellationToken cancellationToken = default);
}
