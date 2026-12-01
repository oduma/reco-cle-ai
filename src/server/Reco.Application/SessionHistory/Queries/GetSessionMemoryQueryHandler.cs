using MediatR;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SessionHistory.Queries;

/// <summary>Handles <see cref="GetSessionMemoryQuery"/>.</summary>
public sealed class GetSessionMemoryQueryHandler(
    ISessionHistoryRepository repository,
    IPromptSetRepository promptSets,
    IAppSettingsRepository settingsRepository,
    IAppSettingsReader settings)
    : IRequestHandler<GetSessionMemoryQuery, MemoryWindow>
{
    /// <summary>The memory capacity used when <c>SESSION_MEMORY_SIZE</c> is missing or unparsable.</summary>
    public const int DefaultMemorySize = 25;

    private static readonly SettingKey MemorySizeKey = SettingKey.Create(AppSettingKeys.SessionMemorySize);

    public async Task<MemoryWindow> Handle(GetSessionMemoryQuery request, CancellationToken cancellationToken)
    {
        var promptSetName = await ActivePromptSetPointer.GetNameAsync(settingsRepository, cancellationToken);

        // A missing set is treated like a session-enabled one (legacy behaviour).
        var promptSet = await promptSets.GetByNameAsync(PromptSetName.Create(promptSetName), cancellationToken);
        if (promptSet is { UseSession: false })
        {
            return MemoryWindow.Create(0, 0);
        }

        var session = await repository.GetSessionAsync(promptSetName, cancellationToken);
        var memorySize = await settings.GetIntAsync(MemorySizeKey, DefaultMemorySize, cancellationToken);

        return MemoryWindow.Create(session.ActiveBlockIds.Count, Math.Max(0, memorySize));
    }
}
