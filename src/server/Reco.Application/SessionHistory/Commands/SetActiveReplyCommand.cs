using Reco.Application.Common.Abstractions;

namespace Reco.Application.SessionHistory.Commands;

/// <summary>
/// Makes an AI reply of the active prompt set's session the one whose suggestions are shown
/// (Phase 9 rewind; Epic #3 FR-2.2). Returns <see langword="false"/> when <paramref name="ReplyId"/>
/// is not positive or is not an active conversation block (maps to 404).
/// </summary>
/// <param name="ReplyId">The AI reply event id.</param>
public sealed record SetActiveReplyCommand(int ReplyId) : ICommand<bool>;
