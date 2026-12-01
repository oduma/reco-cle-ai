using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.LibraryIntegration.Queries;

/// <summary>
/// Resolves the host's location and current weather through the backend proxy (Phase 3C, #4),
/// replacing the browser-side geolocation and weather calls that fail on CORS.
/// </summary>
public sealed record GetEnvironmentalContextQuery : IQuery<EnvironmentalContextResult>;
