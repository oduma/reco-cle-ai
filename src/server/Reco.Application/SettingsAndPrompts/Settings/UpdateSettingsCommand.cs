using Reco.Application.Common.Abstractions;

namespace Reco.Application.SettingsAndPrompts.Settings;

/// <summary>
/// Overwrites application settings (Epic #2 FR-2.3). A blank value deletes the key so the
/// default applies again; any other value is stored verbatim.
/// </summary>
/// <param name="Settings">Raw key/value pairs as received from the client.</param>
public sealed record UpdateSettingsCommand(IReadOnlyDictionary<string, string?> Settings) : ICommand;
