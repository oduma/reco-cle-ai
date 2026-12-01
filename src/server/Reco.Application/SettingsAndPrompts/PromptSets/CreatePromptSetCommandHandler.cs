using MediatR;
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Handles <see cref="CreatePromptSetCommand"/>.</summary>
/// <remarks>
/// No <see cref="IUnitOfWork"/> is needed: <see cref="IPromptSetRepository.AddAsync"/> flushes to obtain
/// the id, and creating a set raises no domain events.
/// </remarks>
public sealed class CreatePromptSetCommandHandler(IPromptSetRepository repository, IDateTimeProvider clock)
    : IRequestHandler<CreatePromptSetCommand, PromptSet>
{
    /// <exception cref="DomainException">The name is blank (thrown before any I/O).</exception>
    /// <exception cref="PromptSetConflictException">A set with the same name (ignoring case) exists.</exception>
    public async Task<PromptSet> Handle(CreatePromptSetCommand request, CancellationToken cancellationToken)
    {
        var name = PromptSetName.Create(request.Name);
        var template = PromptTemplate.Create(request.RecommendationPrompt ?? string.Empty);

        if (await repository.GetByNameAsync(name, cancellationToken) is not null)
        {
            throw new PromptSetConflictException(name.Value);
        }

        var now = clock.UtcNow;
        var id = await repository.AddAsync(PromptSet.Create(0, name, request.UseSession, template, now), cancellationToken);

        // Rebuilt rather than re-read: every value is known and the store only contributes the id.
        return PromptSet.Create(id, name, request.UseSession, template, now);
    }
}
