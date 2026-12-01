using Reco.Application.Common.Abstractions;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>
/// Deletes a prompt set; when it was the active one, activates the first remaining set by name, or
/// re-creates and activates <c>"Default"</c> when none remain (Epic #2 FR-2.8).
/// </summary>
/// <param name="Id">The prompt set id.</param>
public sealed record DeletePromptSetCommand(int Id) : ICommand;
