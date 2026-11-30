namespace Reco.Domain.Common;

/// <summary>
/// Marks something meaningful that happened inside an aggregate.
/// </summary>
public interface IDomainEvent
{
    /// <summary>
    /// Gets the moment the event occurred.
    /// </summary>
    DateTimeOffset OccurredOn { get; }
}
