using Reco.Application.Common.Abstractions;

namespace Reco.Application.SettingsAndPrompts.Settings;

/// <summary>
/// Startup seeding of settings (Epic #2 FR-2.4): refreshes <c>app_setting_defaults</c>, inserts missing
/// defaults into <c>app_settings</c>, then inserts any missing host-supplied environment overrides.
/// </summary>
/// <param name="EnvironmentOverrides">
/// Initial values read from the host environment (e.g. <c>GEMINI_API_KEY</c>, <c>LASTFM_API_KEY</c>,
/// <c>CLEMENTINE_DB_PATH</c>). Blank or null values are ignored; existing DB values are never overwritten.
/// </param>
public sealed record SeedApplicationSettingsCommand(IReadOnlyDictionary<string, string?> EnvironmentOverrides) : ICommand;
