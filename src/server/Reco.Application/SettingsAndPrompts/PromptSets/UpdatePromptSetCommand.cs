using Reco.Application.Common.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>
/// Edits a prompt set and keeps the active-set pointer in step with a rename (Epic #2 FR-2.7).
/// </summary>
/// <param name="Id">The prompt set id.</param>
/// <param name="Name">The new name; trimmed, must not be blank and must not belong to another set.</param>
/// <param name="UseSession">Whether the set keeps its own session memory.</param>
/// <param name="RecommendationPrompt">The recommendation prompt; <see langword="null"/> means empty.</param>
public sealed record UpdatePromptSetCommand(int Id, string Name, bool UseSession, string? RecommendationPrompt)
    : ICommand<PromptSet>;
