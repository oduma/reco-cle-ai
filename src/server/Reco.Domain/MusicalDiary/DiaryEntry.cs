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

        var entry = new DiaryEntry(date, NormalizeContent(content), createdAt);
        entry.RaiseDomainEvent(new DiaryEntryGeneratedEvent(date, wasForcedRegeneration, createdAt));
        return entry;
    }

    /// <summary>
    /// Rehydrates a previously persisted diary entry. Applies no clock invariant and raises no domain events.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="date"/> is <see langword="null"/>.</exception>
    /// <exception cref="DomainException">The content is blank.</exception>
    public static DiaryEntry Restore(DiaryDate date, string? content, DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(date);
        return new DiaryEntry(date, NormalizeContent(content), createdAt);
    }

    private static string NormalizeContent(string? content) =>
        string.IsNullOrWhiteSpace(content)
            ? throw new DomainException("Diary entry content is required.")
            : content.Trim();
}
