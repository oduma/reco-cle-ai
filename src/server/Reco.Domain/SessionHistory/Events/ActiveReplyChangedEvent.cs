using Reco.Domain.Common;

namespace Reco.Domain.SessionHistory.Events;

/// <summary>
/// Raised when the reply whose suggestions are shown changes.
/// </summary>
/// <param name="PromptSetName">The prompt set whose session changed.</param>
/// <param name="PreviousReplyId">The previously active reply, if any.</param>
/// <param name="ActiveReplyId">The newly active reply, if any.</param>
/// <param name="OccurredOn">When the change happened.</param>
public sealed record ActiveReplyChangedEvent(
    string PromptSetName,
    int? PreviousReplyId,
    int? ActiveReplyId,
    DateTimeOffset OccurredOn) : IDomainEvent;
