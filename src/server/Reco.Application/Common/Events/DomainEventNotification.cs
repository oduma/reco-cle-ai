using MediatR;
using Reco.Domain.Common;

namespace Reco.Application.Common.Events;

/// <summary>
/// Wraps a domain event as a MediatR notification so the Domain stays free of MediatR.
/// </summary>
public sealed record DomainEventNotification<TDomainEvent>(TDomainEvent DomainEvent) : INotification
    where TDomainEvent : IDomainEvent;
