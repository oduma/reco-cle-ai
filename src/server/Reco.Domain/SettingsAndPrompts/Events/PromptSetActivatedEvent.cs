using Reco.Domain.Common;

namespace Reco.Domain.SettingsAndPrompts.Events;

/// <summary>
/// Raised when a prompt set becomes the active one.
/// </summary>
/// <param name="PromptSetId">The prompt set id.</param>
/// <param name="Name">The prompt set name.</param>
/// <param name="OccurredOn">When it was activated.</param>
public sealed record PromptSetActivatedEvent(int PromptSetId, PromptSetName Name, DateTimeOffset OccurredOn)
    : IDomainEvent;
