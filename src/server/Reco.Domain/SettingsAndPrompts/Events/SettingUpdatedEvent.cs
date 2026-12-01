using Reco.Domain.Common;

namespace Reco.Domain.SettingsAndPrompts.Events;

/// <summary>
/// Raised when a setting's value is overwritten.
/// </summary>
/// <param name="Key">The setting key.</param>
/// <param name="Value">The new value.</param>
/// <param name="OccurredOn">When the value was written.</param>
public sealed record SettingUpdatedEvent(SettingKey Key, string Value, DateTimeOffset OccurredOn) : IDomainEvent;
