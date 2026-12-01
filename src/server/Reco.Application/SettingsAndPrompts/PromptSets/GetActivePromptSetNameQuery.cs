using Reco.Application.Common.Abstractions;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>
/// Returns the active prompt set name (<c>ACTIVE_PROMPT_SET_NAME</c>), or <c>"Default"</c> when the
/// setting is absent or blank (Epic #2 FR-2.9).
/// </summary>
public sealed record GetActivePromptSetNameQuery : IQuery<string>;
