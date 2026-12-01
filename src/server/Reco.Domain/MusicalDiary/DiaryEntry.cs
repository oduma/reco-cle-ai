using Reco.Domain.Common;
using Reco.Domain.MusicalDiary.Events;

namespace Reco.Domain.MusicalDiary;

/// <summary>
/// An AI-written, first-person diary entry for one past day.
/// </summary>
public sealed class DiaryEntry : AggregateRoot<DiaryDate>
{
    private DiaryEntry(DiaryDate date, string content, DateTimeOffset createdAt)
        : base(date)
    {
        Content = content;
        CreatedAt = createdAt;
    }

    /// <summary>Gets the diary day (same as <see cref="Entity{TId}.Id"/>).</summary>
    public DiaryDate Date => Id;

    /// <summary>Gets the trimmed entry text.</summary>
    public string Content { get; }

    /// <summary>Gets when the entry was generated.</summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>
    /// Creates a diary entry for a past day and raises <see cref="DiaryEntryGeneratedEvent"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="date"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException">The date is not in the past or the content is blank.</exception>
    public static DiaryEntry Create(
        DiaryDate date, string? content, DateOnly utcToday, DateTimeOffset createdAt, bool wasForcedRegeneration)
    {
        ArgumentNullException.ThrowIfNull(date);
        date.EnsureIsPastDate(utcToday);

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new DomainException("Diary entry content is required.");
        }

        var entry = new DiaryEntry(date, content.Trim(), createdAt);
        entry.RaiseDomainEvent(new DiaryEntryGeneratedEvent(date, wasForcedRegeneration, createdAt));
        return entry;
    }
}
