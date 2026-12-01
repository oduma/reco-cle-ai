using Reco.Application.Common.Abstractions;

namespace Reco.Application.SettingsAndPrompts.Settings;

/// <summary>Returns every stored application setting, unmasked (Epic #2 FR-2.1).</summary>
public sealed record GetSettingsQuery : IQuery<IReadOnlyList<SettingItem>>;
