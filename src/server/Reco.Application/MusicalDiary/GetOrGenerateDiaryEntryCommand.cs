using Reco.Application.Common.Abstractions;

namespace Reco.Application.MusicalDiary;

/// <summary>
/// Returns the cached diary entry for a past day, or generates (and caches) a new one
/// (Epic #2 FR-3.2).
/// </summary>
/// <param name="Date">The day, strictly "yyyy-MM-dd" and before today (UTC).</param>
/// <param name="Force">Regenerate even when a cached entry exists.</param>
/// <param name="Provider">The provider wire value ("gemini", "inner-whisper", "inner-shout"); anything else uses Gemini.</param>
public sealed record GetOrGenerateDiaryEntryCommand(string Date, bool Force = false, string? Provider = null)
    : ICommand<DiaryEntryResult>;
