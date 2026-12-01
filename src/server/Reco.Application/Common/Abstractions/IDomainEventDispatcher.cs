using Reco.Domain.Common;

namespace Reco.Application.Common.Abstractions;

/// <summary>Publishes domain events raised by aggregates to their application-level handlers.</summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}
