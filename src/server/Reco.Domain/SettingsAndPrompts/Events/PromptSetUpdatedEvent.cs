using Reco.Domain.Common;

namespace Reco.Domain.SettingsAndPrompts.Events;

/// <summary>
/// Raised when a prompt set is edited.
/// </summary>
/// <param name="PromptSetId">The prompt set id.</param>
/// <param name="PreviousName">The name before the edit (lets handlers follow a rename).</param>
/// <param name="Name">The name after the edit.</param>
/// <param name="UseSession">Whether the set keeps its own session memory.</param>
/// <param name="OccurredOn">When the edit happened.</param>
public sealed record PromptSetUpdatedEvent(
    int PromptSetId,
    PromptSetName PreviousName,
    PromptSetName Name,
    bool UseSession,
    DateTimeOffset OccurredOn) : IDomainEvent;
