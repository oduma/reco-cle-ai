using MediatR;
using Reco.Application.SettingsAndPrompts.Abstractions;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Handles <see cref="GetActivePromptSetNameQuery"/>.</summary>
public sealed class GetActivePromptSetNameQueryHandler(IAppSettingsRepository settings)
    : IRequestHandler<GetActivePromptSetNameQuery, string>
{
    public Task<string> Handle(GetActivePromptSetNameQuery request, CancellationToken cancellationToken) =>
        ActivePromptSetPointer.GetNameAsync(settings, cancellationToken);
}
