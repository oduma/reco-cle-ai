using Reco.Application.Common.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Creates a prompt set and returns it with its generated id (Epic #2 FR-2.6).</summary>
/// <param name="Name">The set name; trimmed, must not be blank and must be unique ignoring case.</param>
/// <param name="UseSession">Whether the set keeps its own session memory.</param>
/// <param name="RecommendationPrompt">The recommendation prompt; <see langword="null"/> means empty.</param>
public sealed record CreatePromptSetCommand(string Name, bool UseSession, string? RecommendationPrompt)
    : ICommand<PromptSet>;
