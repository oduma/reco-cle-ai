using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.Common;

namespace Reco.Application.SessionHistory.Commands;

/// <summary>Handles <see cref="BustSessionMemoryCommand"/>.</summary>
public sealed class BustSessionMemoryCommandHandler(
    ISessionHistoryRepository repository,
    IAppSettingsRepository settings,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher dispatcher,
    IDateTimeProvider clock)
    : IRequestHandler<BustSessionMemoryCommand>
{
    public async Task Handle(BustSessionMemoryCommand request, CancellationToken cancellationToken)
    {
        var promptSetName = await ActivePromptSetPointer.GetNameAsync(settings, cancellationToken);
        var session = await repository.GetSessionAsync(promptSetName, cancellationToken);

        session.Bust(clock.UtcNow);

        await repository.DeactivateAllAsync(promptSetName, cancellationToken);
        await repository.SaveActiveReplyAsync(session, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        List<IDomainEvent> events = [.. session.DomainEvents];
        await dispatcher.DispatchAsync(events, cancellationToken);
        session.ClearDomainEvents();
    }
}
