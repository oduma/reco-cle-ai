using Reco.Application.Common.Abstractions;
using Reco.Domain.SessionHistory;

namespace Reco.Application.SessionHistory.Queries;

/// <summary>
/// Returns how much of the active prompt set's session memory is used (Epic #3 FR-2.2): active AI
/// replies against <c>SESSION_MEMORY_SIZE</c>, or <c>0/0</c> when the set does not use a session.
/// </summary>
public sealed record GetSessionMemoryQuery : IQuery<MemoryWindow>;
