using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.Abstractions;

/// <summary>
/// Persistence port for the user-editable <c>app_settings</c> table and the canonical
/// <c>app_setting_defaults</c> table. Implemented by Phase 3A (#2).
/// </summary>
/// <remarks>
/// Writes are committed by <see cref="Common.Abstractions.IUnitOfWork"/>. Read-only callers that only
/// need typed values should depend on <see cref="IAppSettingsReader"/> instead.
/// </remarks>
public interface IAppSettingsRepository
{
    /// <summary>Returns the stored setting for <paramref name="key"/>, or <see langword="null"/> when absent. Phase 3A (#2).</summary>
    Task<AppSetting?> GetAsync(SettingKey key, CancellationToken cancellationToken = default);

    /// <summary>Returns every stored setting, secrets included; callers decide what to expose. Phase 3A (#2).</summary>
    Task<IReadOnlyList<AppSetting>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Inserts the setting, or overwrites the value of the existing row with the same key. Phase 3A (#2).</summary>
    Task UpsertAsync(AppSetting setting, CancellationToken cancellationToken = default);

    /// <summary>Deletes the setting for <paramref name="key"/>; a missing key is a no-op. Phase 3A (#2).</summary>
    Task DeleteAsync(SettingKey key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserts each default into <c>app_settings</c> only when its key does not exist yet, so user
    /// edits survive restarts (startup seeding). Phase 3A (#2).
    /// </summary>
    Task SeedDefaultsAsync(IReadOnlyDictionary<SettingKey, string> defaults, CancellationToken cancellationToken = default);

    /// <summary>
    /// Upserts every entry into <c>app_setting_defaults</c>, always overwriting so canonical defaults
    /// track app upgrades. Never touches <c>app_settings</c>. Phase 3A (#2).
    /// </summary>
    Task WriteDefaultsAsync(IReadOnlyDictionary<SettingKey, string> defaults, CancellationToken cancellationToken = default);

    /// <summary>Returns every row of <c>app_setting_defaults</c> (served by <c>GET /api/settings/defaults</c>). Phase 3A (#2).</summary>
    Task<IReadOnlyDictionary<SettingKey, string>> GetDefaultsAsync(CancellationToken cancellationToken = default);
}
