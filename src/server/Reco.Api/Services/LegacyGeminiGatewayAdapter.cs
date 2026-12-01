using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;

namespace Reco.Api.Services;

/// <summary>
/// Temporary <see cref="IGeminiGateway"/> over the legacy <see cref="IGeminiGatewayService"/> so the
/// Musical Diary handlers resolve before Phase 3B (#3) registers the Infrastructure gateway
/// (Epic #2 FR-5.4). Registered with <c>TryAddScoped</c>, so a real registration always wins.
/// </summary>
public sealed class LegacyGeminiGatewayAdapter(IGeminiGatewayService legacy) : IGeminiGateway
{
    public Task<LlmRecommendationResult> GetRecommendationAsync(
        string prompt,
        IReadOnlyList<ConversationMessage> history,
        string? systemInstruction = null,
        string? model = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(
            "Recommendations are not available through the legacy Gemini adapter until Phase 3B registers the Infrastructure gateway.");

    public Task<string> GenerateDiaryEntryAsync(
        string prompt,
        string? model = null,
        CancellationToken cancellationToken = default) =>
        legacy.GenerateDiaryEntryAsync(prompt, model, cancellationToken);
}
