using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>The single ordering rule for prompt sets: by name, ignoring case.</summary>
internal static class PromptSetOrdering
{
    public static List<PromptSet> OrderedByName(this IEnumerable<PromptSet> promptSets) =>
        [.. promptSets.OrderBy(promptSet => promptSet.Name.Value, StringComparer.OrdinalIgnoreCase)];
}
