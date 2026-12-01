using Reco.Domain.Common;

namespace Reco.Domain.MusicalDiary.Events;

/// <summary>
/// Raised when a diary entry is generated for a day.
/// </summary>
/// <param name="Date">The diary day.</param>
/// <param name="WasForcedRegeneration">Whether an existing entry was replaced on request.</param>
/// <param name="OccurredOn">When the entry was generated.</param>
public sealed record DiaryEntryGeneratedEvent(
    DiaryDate Date,
    bool WasForcedRegeneration,
    DateTimeOffset OccurredOn) : IDomainEvent;
