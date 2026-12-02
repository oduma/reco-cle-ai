using Reco.Domain.Recommendations;

namespace Reco.Application.Recommendations.Models;

/// <summary>
/// The outcome of <see cref="Commands.GetRecommendationsCommand"/>.
/// </summary>
/// <param name="Narrative">The AI reply text (may be empty when the provider answer was degraded).</param>
/// <param name="Tracks">The tracks to show, in provider order, with library status and album art.</param>
/// <param name="Message">A user-facing notice (no tracks, library unavailable), or <see langword="null"/>.</param>
/// <param name="ProviderUsed">The provider that actually answered (<see cref="ProviderPreference.Value"/> is the wire value).</param>
/// <param name="UsedFallback">Whether a local provider failed transiently and Gemini answered instead.</param>
/// <param name="AiReplyEventId">The stored ai-reply event id, or <c>0</c> when the narrative was blank.</param>
/// <param name="Mode">The resolved chat mode of the turn (never <see langword="null"/>).</param>
public sealed record GetRecommendationsResult(
    string Narrative,
    IReadOnlyList<EnrichedTrack> Tracks,
    string? Message,
    ProviderPreference ProviderUsed,
    bool UsedFallback,
    int AiReplyEventId,
    ChatMode Mode);
