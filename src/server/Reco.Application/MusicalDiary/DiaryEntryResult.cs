namespace Reco.Application.MusicalDiary;

/// <summary>A diary entry as returned to the API.</summary>
/// <param name="Content">The entry text.</param>
/// <param name="IsFromCache">Whether the entry was served from the <c>diary_entries</c> cache.</param>
/// <param name="GeneratedAt">When the entry was generated.</param>
public sealed record DiaryEntryResult(string Content, bool IsFromCache, DateTimeOffset GeneratedAt);
