using Reco.Domain.Common;

namespace Reco.Domain.SessionHistory.Events;

/// <summary>
/// Raised when the user clears a prompt set's session memory.
/// </summary>
/// <param name="PromptSetName">The prompt set whose memory was cleared.</param>
/// <param name="OccurredOn">When the memory was cleared.</param>
public sealed record SessionMemoryBustedEvent(string PromptSetName, DateTimeOffset OccurredOn) : IDomainEvent;
