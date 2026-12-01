using Reco.Application.Common.Abstractions;

namespace Reco.Application.SettingsAndPrompts.Settings;

/// <summary>
/// Returns the canonical defaults from <c>app_setting_defaults</c> as a flat, case-insensitive
/// dictionary (Epic #2 FR-2.2).
/// </summary>
public sealed record GetSettingDefaultsQuery : IQuery<IReadOnlyDictionary<string, string>>;
