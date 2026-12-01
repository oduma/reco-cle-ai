using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>
/// Reads and writes the <c>ACTIVE_PROMPT_SET_NAME</c> setting that points at the active prompt set.
/// Writes follow the same <see cref="AppSetting"/> Create/UpdateValue path as the settings commands,
/// so every write raises a <see cref="Domain.SettingsAndPrompts.Events.SettingUpdatedEvent"/>.
/// </summary>
internal static class ActivePromptSetPointer
{
    private static readonly SettingKey Key = SettingKey.Create(AppSettingKeys.ActivePromptSetName);

    /// <summary>Returns the stored active name, or <c>"Default"</c> when absent or blank.</summary>
    public static async Task<string> GetNameAsync(IAppSettingsRepository settings, CancellationToken cancellationToken)
    {
        var setting = await settings.GetAsync(Key, cancellationToken);
        return string.IsNullOrWhiteSpace(setting?.Value) ? PromptSetName.Default.Value : setting.Value;
    }

    /// <summary>Returns whether <paramref name="name"/> is the active prompt set (ignoring case).</summary>
    public static async Task<bool> IsActiveAsync(
        IAppSettingsRepository settings, PromptSetName name, CancellationToken cancellationToken) =>
        PromptSetName.Create(await GetNameAsync(settings, cancellationToken)).Equals(name);

    /// <summary>
    /// Points the active setting at <paramref name="name"/> (not yet committed) and returns the
    /// setting so the caller can dispatch its events after saving.
    /// </summary>
    public static async Task<AppSetting> SetNameAsync(
        IAppSettingsRepository settings, PromptSetName name, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var setting = await settings.GetAsync(Key, cancellationToken) ?? AppSetting.Create(Key, name.Value, now);
        setting.UpdateValue(name.Value, now);
        await settings.UpsertAsync(setting, cancellationToken);
        return setting;
    }
}
