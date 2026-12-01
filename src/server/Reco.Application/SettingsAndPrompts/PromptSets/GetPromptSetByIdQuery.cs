using Reco.Application.Common.Abstractions;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.SettingsAndPrompts.PromptSets;

/// <summary>Returns the prompt set with <paramref name="Id"/>, or <see langword="null"/>.</summary>
/// <param name="Id">The prompt set id.</param>
public sealed record GetPromptSetByIdQuery(int Id) : IQuery<PromptSet?>;
