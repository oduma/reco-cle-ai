using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Handles <see cref="SetActivePromptSetCommand"/>.</summary>
public sealed class SetActivePromptSetCommandHandler(
    IPromptSetRepository promptSets,
    IAppSettingsRepository settings,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher dispatcher,
    IDateTimeProvider clock)
    : IRequestHandler<SetActivePromptSetCommand>
{
    /// <exception cref="DomainException">The name is blank (thrown before any I/O).</exception>
    /// <exception cref="PromptSetNotFoundException">No set has the given name.</exception>
    public async Task Handle(SetActivePromptSetCommand request, CancellationToken cancellationToken)
    {
        var name = PromptSetName.Create(request.Name);

        var existing = await promptSets.GetByNameAsync(name, cancellationToken)
            ?? throw new PromptSetNotFoundException(name.Value);

        var now = clock.UtcNow;
        existing.Activate(now);

        // Store the set's own spelling, not the caller's casing.
        var pointer = await ActivePromptSetPointer.SetNameAsync(settings, existing.Name, now, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        List<IDomainEvent> events = [.. existing.DomainEvents, .. pointer.DomainEvents];
        await dispatcher.DispatchAsync(events, cancellationToken);
        existing.ClearDomainEvents();
        pointer.ClearDomainEvents();
    }
}
