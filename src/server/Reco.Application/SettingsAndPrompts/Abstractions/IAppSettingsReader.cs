using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.Abstractions;

/// <summary>
/// Typed, read-only view of the effective application settings, consumed by every bounded context
/// (provider URLs, model names, thresholds, feature flags). Implemented by Phase 3A (#2); consumed
/// by Phase 3B (#3) and Phase 3C (#4).
/// </summary>
/// <remarks>
/// Resolution order (Phase 19 behaviour): the <c>app_settings</c> value; then, for secret keys
/// (<see cref="SettingKey.IsSecret"/>) only, the environment variable of the same name; then
/// <c>fallback</c>. A blank or unparsable stored value resolves to <c>fallback</c>.
/// Values are read on every call so changes take effect without a restart.
/// </remarks>
public interface IAppSettingsReader
{
    /// <summary>Returns the effective string value for <paramref name="key"/>, or <paramref name="fallback"/>. Phase 3A (#2).</summary>
    Task<string> GetStringAsync(SettingKey key, string fallback, CancellationToken cancellationToken = default);

    /// <summary>Returns the value parsed as an invariant-culture <see cref="int"/>, or <paramref name="fallback"/>. Phase 3A (#2).</summary>
    Task<int> GetIntAsync(SettingKey key, int fallback, CancellationToken cancellationToken = default);

    /// <summary>Returns the value parsed as an invariant-culture <see cref="double"/>, or <paramref name="fallback"/>. Phase 3A (#2).</summary>
    Task<double> GetDoubleAsync(SettingKey key, double fallback, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the value parsed case-insensitively as <c>true</c>/<c>false</c> (e.g. <c>USE_USER_LOCATION</c>),
    /// or <paramref name="fallback"/>. Phase 3A (#2).
    /// </summary>
    Task<bool> GetBoolAsync(SettingKey key, bool fallback, CancellationToken cancellationToken = default);
}
