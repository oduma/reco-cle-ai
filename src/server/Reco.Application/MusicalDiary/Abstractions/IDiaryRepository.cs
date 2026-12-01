using Reco.Domain.MusicalDiary;

namespace Reco.Application.MusicalDiary.Abstractions;

/// <summary>
/// Persistence port for the Musical Diary: cached <see cref="DiaryEntry"/> aggregates
/// (<c>diary_entries</c>) and the per-day activity read from <c>session_events</c>.
/// Implemented by Phase 3A (#2).
/// </summary>
public interface IDiaryRepository
{
    /// <summary>
    /// Returns the cached entry for <paramref name="date"/> (content and generation time), or
    /// <see langword="null"/> when none has been generated. Phase 3A (#2).
    /// </summary>
    Task<DiaryEntry?> GetAsync(DiaryDate date, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserts the entry, or replaces the cached entry for the same date (forced regeneration).
    /// Phase 3A (#2).
    /// </summary>
    Task SaveAsync(DiaryEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns every date strictly before <paramref name="before"/> (normally
    /// <see cref="Common.Abstractions.IDateTimeProvider.UtcToday"/>) with at least one user prompt,
    /// across all prompt sets and including evicted events, in ascending order. Phase 3A (#2).
    /// </summary>
    Task<IReadOnlyList<DiaryDate>> GetActiveDatesAsync(DateOnly before, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the user prompts recorded on <paramref name="date"/> in chronological order, or
    /// <see langword="null"/> when the day has no prompts. Phase 3A (#2).
    /// </summary>
    Task<DiaryDayActivity?> GetDayActivityAsync(DiaryDate date, CancellationToken cancellationToken = default);
}
