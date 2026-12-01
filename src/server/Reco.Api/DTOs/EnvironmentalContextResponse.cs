namespace Reco.Api.DTOs;

/// <summary>
/// Response body for <c>GET /api/environment/context</c> (Phase 3C). Every member is
/// <see langword="null"/> when the location (and therefore the weather) cannot be resolved.
/// </summary>
public sealed record EnvironmentalContextResponse(
    string? LocationLabel,
    string? LocationContext,
    string? WeatherContext
);
