using Reco.Application.Common.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Returns every prompt set ordered by name, ignoring case (Epic #2 FR-2.5).</summary>
public sealed record GetAllPromptSetsQuery : IQuery<IReadOnlyList<PromptSet>>;
