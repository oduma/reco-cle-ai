namespace Reco.Application.LibraryIntegration.Models;

/// <summary>
/// The user's environmental context resolved on the backend (Phase 3C, #4): the location label shown
/// in the header plus the location and weather sentences appended to recommendation prompts. Each
/// member is <see langword="null"/> when that part of the context is unavailable.
/// </summary>
/// <param name="LocationLabel">The display label (e.g. <c>"Paris, France"</c>), or <see langword="null"/>.</param>
/// <param name="LocationContext">The location prompt sentence, or <see langword="null"/>.</param>
/// <param name="WeatherContext">The weather prompt sentence, or <see langword="null"/>.</param>
public sealed record EnvironmentalContextResult(string? LocationLabel, string? LocationContext, string? WeatherContext);
