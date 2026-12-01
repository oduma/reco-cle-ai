using Reco.Application.Common.Abstractions;

namespace Reco.Application.MusicalDiary;

/// <summary>
/// Returns every past day with at least one user prompt, as ascending ISO "yyyy-MM-dd" strings
/// (Epic #2 FR-3.1).
/// </summary>
public sealed record GetActiveDiaryDatesQuery : IQuery<IReadOnlyList<string>>;
