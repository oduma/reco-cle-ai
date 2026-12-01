using Reco.Application.Common.Abstractions;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Makes the named prompt set the active one (Epic #2 FR-2.9).</summary>
/// <param name="Name">The set name; trimmed and matched ignoring case.</param>
public sealed record SetActivePromptSetCommand(string Name) : ICommand;
