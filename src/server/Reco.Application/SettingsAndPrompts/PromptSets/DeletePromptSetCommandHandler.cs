using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Handles <see cref="DeletePromptSetCommand"/>.</summary>
/// <remarks>
/// All mutations are committed by a single <see cref="IUnitOfWork.SaveChangesAsync"/>, except when the
/// last set is deleted: <see cref="IPromptSetRepository.AddAsync"/> flushes by contract, so the
/// re-created <c>"Default"</c> set (and the pending delete) is committed at that point.
/// </remarks>
public sealed class DeletePromptSetCommandHandler(
    IPromptSetRepository promptSets,
    IAppSettingsRepository settings,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher dispatcher,
    IDateTimeProvider clock)
    : IRequestHandler<DeletePromptSetCommand>
{
    /// <exception cref="PromptSetNotFoundException">No set has the given id.</exception>
    public async Task Handle(DeletePromptSetCommand request, CancellationToken cancellationToken)
    {
        var existing = await promptSets.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new PromptSetNotFoundException(request.Id);

        await promptSets.DeleteAsync(request.Id, cancellationToken);

        AppSetting? pointer = null;
        if (await ActivePromptSetPointer.IsActiveAsync(settings, existing.Name, cancellationToken))
        {
            var now = clock.UtcNow;
            var next = await ChooseNextActiveAsync(request.Id, now, cancellationToken);
            pointer = await ActivePromptSetPointer.SetNameAsync(settings, next, now, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Deleting a set raises no events of its own; only a re-pointed setting has any.
        if (pointer is null)
        {
            return;
        }

        await dispatcher.DispatchAsync([.. pointer.DomainEvents], cancellationToken);
        pointer.ClearDomainEvents();
    }

    private async Task<PromptSetName> ChooseNextActiveAsync(int deletedId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // The delete is not committed yet, so the repository may still return the deleted row.
        var remaining = (await promptSets.GetAllAsync(cancellationToken))
            .Where(promptSet => promptSet.Id != deletedId)
            .OrderedByName();

        if (remaining.Count > 0)
        {
            return remaining[0].Name;
        }

        var recreated = PromptSet.Create(0, PromptSetName.Default, useSession: true, PromptTemplate.Create(string.Empty), now);
        await promptSets.AddAsync(recreated, cancellationToken);
        return PromptSetName.Default;
    }
}
