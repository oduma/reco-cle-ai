namespace Reco.Application.SettingsAndPrompts.Settings;

/// <summary>
/// A stored application setting exactly as persisted (secrets included, unmasked — Localhost Policy A1/A2).
/// </summary>
/// <param name="Key">The setting key with its stored casing.</param>
/// <param name="Value">The verbatim value.</param>
public sealed record SettingItem(string Key, string Value);
