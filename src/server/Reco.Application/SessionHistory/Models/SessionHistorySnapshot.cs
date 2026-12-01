namespace Reco.Application.SessionHistory.Models;

/// <summary>
/// The active conversation of one prompt set, oldest turn first, plus the AI reply whose
/// suggestions are shown (Phase 9). Read model returned by
/// <see cref="Abstractions.ISessionHistoryRepository.GetSnapshotAsync"/>. Owned by Phase 3B (#3).
/// </summary>
/// <param name="Turns">The active user and AI turns in chronological order.</param>
/// <param name="ActiveReplyId">The active AI reply id, or <see langword="null"/>.</param>
public sealed record SessionHistorySnapshot(IReadOnlyList<SessionHistoryTurn> Turns, int? ActiveReplyId);
