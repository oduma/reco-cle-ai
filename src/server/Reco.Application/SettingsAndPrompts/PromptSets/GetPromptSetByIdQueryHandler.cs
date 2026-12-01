using MediatR;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Handles <see cref="GetPromptSetByIdQuery"/>.</summary>
public sealed class GetPromptSetByIdQueryHandler(IPromptSetRepository repository)
    : IRequestHandler<GetPromptSetByIdQuery, PromptSet?>
{
    public Task<PromptSet?> Handle(GetPromptSetByIdQuery request, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(request.Id, cancellationToken);
}
