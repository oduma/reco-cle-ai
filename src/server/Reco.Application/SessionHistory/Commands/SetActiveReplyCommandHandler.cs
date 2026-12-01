using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.Common;

namespace Reco.Application.SessionHistory.Commands;

/// <summary>Handles <see cref="SetActiveReplyCommand"/>.</summary>
public sealed class SetActiveReplyCommandHandler(
    ISessionHistoryRepository repository,
    IAppSettingsRepository settings,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher dispatcher,
    IDateTimeProvider clock)
    : IRequestHandler<SetActiveReplyCommand, bool>
{
    public async Task<bool> Handle(SetActiveReplyCommand request, CancellationToken cancellationToken)
    {
        if (request.ReplyId <= 0)
        {
            return false;
        }

        var promptSetName = await ActivePromptSetPointer.GetNameAsync(settings, cancellationToken);
        var session = await repository.GetSessionAsync(promptSetName, cancellationToken);

        // Each active conversation block is keyed by its AI reply id.
        if (!session.ActiveBlockIds.Contains(request.ReplyId))
        {
            return false;
        }

        session.SetActiveReply(request.ReplyId, clock.UtcNow);

        await repository.SaveActiveReplyAsync(session, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        List<IDomainEvent> events = [.. session.DomainEvents];
        await dispatcher.DispatchAsync(events, cancellationToken);
        session.ClearDomainEvents();
        return true;
    }
}
