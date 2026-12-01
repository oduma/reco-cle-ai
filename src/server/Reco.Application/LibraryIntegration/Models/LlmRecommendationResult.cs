using Reco.Domain.Recommendations;

namespace Reco.Application.LibraryIntegration.Models;

/// <summary>
/// The normalized answer of an <see cref="Abstractions.ILlmGateway"/>: the narrative reply and the
/// suggested tracks. Owned by Phase 3B (#3).
/// </summary>
/// <param name="Narrative">
/// The reply text. Empty (never <see langword="null"/>) when the provider returned no narrative or
/// unparsable JSON, matching the legacy degraded behaviour.
/// </param>
/// <param name="Tracks">
/// The suggested tracks in provider order. Gateways drop items whose title or artist is blank,
/// because <see cref="TrackIdentity.Create"/> rejects them.
/// </param>
public sealed record LlmRecommendationResult(string Narrative, IReadOnlyList<TrackIdentity> Tracks);
