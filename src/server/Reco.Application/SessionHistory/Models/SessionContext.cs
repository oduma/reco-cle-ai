using Reco.Application.LibraryIntegration.Models;

namespace Reco.Application.SessionHistory.Models;

/// <summary>
/// The AI conversation context rebuilt from the active session log of one prompt set. Produced by
/// <see cref="SessionContextAssembler"/>. Owned by Phase 3B (#3).
/// </summary>
/// <param name="History">The user and model turns, oldest first.</param>
/// <param name="Preamble">The temporal session preamble, or <see langword="null"/> when the log is empty.</param>
public sealed record SessionContext(IReadOnlyList<ConversationMessage> History, string? Preamble);
