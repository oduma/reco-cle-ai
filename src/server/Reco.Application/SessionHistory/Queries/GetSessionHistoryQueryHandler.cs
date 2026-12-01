using MediatR;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.PromptSets;

namespace Reco.Application.SessionHistory.Queries;

/// <summary>Handles <see cref="GetSessionHistoryQuery"/>.</summary>
public sealed class GetSessionHistoryQueryHandler(
    ISessionHistoryRepository repository,
    IAppSettingsRepository settings)
    : IRequestHandler<GetSessionHistoryQuery, SessionHistorySnapshot>
{
    public async Task<SessionHistorySnapshot> Handle(GetSessionHistoryQuery request, CancellationToken cancellationToken)
    {
        var promptSetName = await ActivePromptSetPointer.GetNameAsync(settings, cancellationToken);
        return await repository.GetSnapshotAsync(promptSetName, cancellationToken);
    }
}
