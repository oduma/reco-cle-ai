using MediatR;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Handles <see cref="GetPromptSetByNameQuery"/>.</summary>
public sealed class GetPromptSetByNameQueryHandler(IPromptSetRepository repository)
    : IRequestHandler<GetPromptSetByNameQuery, PromptSet?>
{
    public async Task<PromptSet?> Handle(GetPromptSetByNameQuery request, CancellationToken cancellationToken)
    {
        // A blank name can never match, so answer "not found" instead of failing validation.
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return null;
        }

        return await repository.GetByNameAsync(PromptSetName.Create(request.Name), cancellationToken);
    }
}
