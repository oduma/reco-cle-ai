using MediatR;
using Reco.Application.SettingsAndPrompts.PromptSets;
using ApiPromptSet = Reco.Api.Models.PromptSet;
using DomainPromptSet = Reco.Domain.SettingsAndPrompts.PromptSet;

namespace Reco.Api.Services;

/// <summary>
/// Legacy <see cref="IPromptSetService"/> bridge onto the Phase 3A prompt set handlers
/// (Epic #2 FR-5.4). Registered as a Singleton, so each call opens its own async scope to resolve the
/// scoped <see cref="ISender"/> (no captive dependency).
/// </summary>
/// <remarks>
/// Lifecycle rules (uniqueness, active-pointer re-pointing, re-creating "Default") live in the handlers,
/// which throw <c>PromptSetNotFoundException</c>, <c>PromptSetConflictException</c> or
/// <c>DomainException</c> where the legacy ADO.NET code silently no-oped or hit a SQLite constraint.
/// </remarks>
public sealed class PromptSetService(IServiceScopeFactory scopeFactory) : IPromptSetService
{
    public async Task<IReadOnlyList<ApiPromptSet>> GetAllAsync()
    {
        var sets = await SendAsync(new GetAllPromptSetsQuery());
        return [.. sets.Select(ToApi)];
    }

    public async Task<ApiPromptSet?> GetByNameAsync(string name) =>
        ToApiOrNull(await SendAsync(new GetPromptSetByNameQuery(name)));

    public async Task<ApiPromptSet?> GetByIdAsync(int id) =>
        ToApiOrNull(await SendAsync(new GetPromptSetByIdQuery(id)));

    public async Task<ApiPromptSet> CreateAsync(string name, bool useSession, string recommendationPrompt) =>
        ToApi(await SendAsync(new CreatePromptSetCommand(name, useSession, recommendationPrompt)));

    public async Task<ApiPromptSet> UpdateAsync(int id, string name, bool useSession, string recommendationPrompt) =>
        ToApi(await SendAsync(new UpdatePromptSetCommand(id, name, useSession, recommendationPrompt)));

    public async Task DeleteAsync(int id)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new DeletePromptSetCommand(id));
    }

    public Task<string> GetActivePromptSetNameAsync() => SendAsync(new GetActivePromptSetNameQuery());

    public async Task SetActivePromptSetNameAsync(string name)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SetActivePromptSetCommand(name));
    }

    private async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private static ApiPromptSet? ToApiOrNull(DomainPromptSet? promptSet) =>
        promptSet is null ? null : ToApi(promptSet);

    private static ApiPromptSet ToApi(DomainPromptSet promptSet) =>
        new(promptSet.Id, promptSet.Name.Value, promptSet.UseSession, promptSet.Template.Text);
}
