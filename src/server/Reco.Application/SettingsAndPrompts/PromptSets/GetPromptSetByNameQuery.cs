using Reco.Application.Common.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>
/// Returns the prompt set whose name matches <paramref name="Name"/> (trimmed, ignoring case), or
/// <see langword="null"/>.
/// </summary>
/// <remarks>
/// This is a lookup used by the legacy <c>IPromptSetService</c> bridge, not a validating command:
/// a null, empty or whitespace name cannot match any set, so it returns <see langword="null"/>
/// instead of throwing a <see cref="Domain.Common.DomainException"/>.
/// </remarks>
/// <param name="Name">The name to look up.</param>
public sealed record GetPromptSetByNameQuery(string Name) : IQuery<PromptSet?>;
