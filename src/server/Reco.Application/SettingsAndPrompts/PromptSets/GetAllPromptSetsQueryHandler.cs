using MediatR;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Handles <see cref="GetAllPromptSetsQuery"/>.</summary>
public sealed class GetAllPromptSetsQueryHandler(IPromptSetRepository repository)
    : IRequestHandler<GetAllPromptSetsQuery, IReadOnlyList<PromptSet>>
{
    public async Task<IReadOnlyList<PromptSet>> Handle(GetAllPromptSetsQuery request, CancellationToken cancellationToken)
    {
        // Sorted here as well, so the order never depends on the repository implementation.
        var promptSets = await repository.GetAllAsync(cancellationToken);
        return promptSets.OrderedByName();
    }
}
