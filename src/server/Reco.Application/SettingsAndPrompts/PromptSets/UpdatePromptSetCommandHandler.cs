using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Handles <see cref="UpdatePromptSetCommand"/>.</summary>
public sealed class UpdatePromptSetCommandHandler(
    IPromptSetRepository promptSets,
    IAppSettingsRepository settings,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher dispatcher,
    IDateTimeProvider clock)
    : IRequestHandler<UpdatePromptSetCommand, PromptSet>
{
    /// <exception cref="DomainException">The name is blank (thrown before any I/O).</exception>
    /// <exception cref="PromptSetNotFoundException">No set has the given id.</exception>
    /// <exception cref="PromptSetConflictException">Another set already uses the new name.</exception>
    public async Task<PromptSet> Handle(UpdatePromptSetCommand request, CancellationToken cancellationToken)
    {
        var name = PromptSetName.Create(request.Name);
        var template = PromptTemplate.Create(request.RecommendationPrompt ?? string.Empty);

        var existing = await promptSets.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new PromptSetNotFoundException(request.Id);

        // A case-only rename keeps the same identity, so only a genuinely different name can clash.
        if (!existing.Name.Equals(name) && await promptSets.GetByNameAsync(name, cancellationToken) is not null)
        {
            throw new PromptSetConflictException(name.Value);
        }

        var previousName = existing.Name;
        var now = clock.UtcNow;
        existing.Update(name, request.UseSession, template, now);
        await promptSets.UpdateAsync(existing, cancellationToken);

        // Any change of the stored text (letter case included) re-points the active setting,
        // so the pointer always carries the set's canonical spelling.
        AppSetting? pointer = null;
        var renamed = !string.Equals(previousName.Value, name.Value, StringComparison.Ordinal);
        if (renamed && await ActivePromptSetPointer.IsActiveAsync(settings, previousName, cancellationToken))
        {
            pointer = await ActivePromptSetPointer.SetNameAsync(settings, name, now, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Update always raises PromptSetUpdatedEvent, so there is always something to dispatch.
        List<IDomainEvent> events = [.. existing.DomainEvents, .. pointer?.DomainEvents ?? []];
        await dispatcher.DispatchAsync(events, cancellationToken);
        existing.ClearDomainEvents();
        pointer?.ClearDomainEvents();

        return existing;
    }
}
