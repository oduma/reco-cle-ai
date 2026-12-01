using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.LibraryIntegration.Abstractions;

/// <summary>
/// Provider-neutral large-language-model port. Implemented by Phase 3B (#3) adapters
/// (<see cref="IGeminiGateway"/>, <see cref="IOllamaGateway"/>); consumed by the recommendation
/// handlers (Phase 3B, #3) and Musical Diary generation (Phase 3A, #2).
/// </summary>
/// <remarks>
/// Implementations own transport, JSON parsing, rate-limit retries and provider credentials.
/// Unrecoverable provider failures surface as exceptions (never as provider payloads); a parsable but
/// empty answer is a value (see <see cref="LlmRecommendationResult"/>).
/// </remarks>
public interface ILlmGateway
{
    /// <summary>
    /// Asks the model for a narrative reply and track suggestions. Phase 3B (#3).
    /// </summary>
    /// <param name="prompt">The current user prompt, already enriched (preamble, mood, location, weather).</param>
    /// <param name="history">Earlier turns, oldest first; may be empty.</param>
    /// <param name="systemInstruction">The complete system instruction, or <see langword="null"/> for none.</param>
    /// <param name="model">The model name, or <see langword="null"/> for the gateway's configured default.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<LlmRecommendationResult> GetRecommendationAsync(
        string prompt,
        IReadOnlyList<ConversationMessage> history,
        string? systemInstruction = null,
        string? model = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a first-person Musical Diary entry as plain text. Phase 3A (#2).
    /// </summary>
    /// <param name="prompt">The diary prompt describing the day's activity.</param>
    /// <param name="model">The model name, or <see langword="null"/> for the gateway's configured default.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<string> GenerateDiaryEntryAsync(
        string prompt,
        string? model = null,
        CancellationToken cancellationToken = default);
}
