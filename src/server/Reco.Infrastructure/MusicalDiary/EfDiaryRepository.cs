using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Reco.Application.Common.Abstractions;
using Reco.Application.MusicalDiary.Abstractions;
using Reco.Domain.MusicalDiary;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Infrastructure.Common;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.MusicalDiary;

/// <summary>
/// EF Core implementation of <see cref="IDiaryRepository"/> over <c>diary_entries</c> (read/write) and
/// <c>session_events</c> (read-only). Writes are only staged; <see cref="IUnitOfWork"/> commits them.
/// </summary>
/// <remarks>
/// Days are UTC calendar days, matching the legacy SQLite <c>DATE(timestamp)</c> grouping: offsets are honoured,
/// offset-less values are UTC and unparsable values are ignored. SQL only narrows the candidate rows by the
/// ISO <c>yyyy-MM-dd</c> text prefix (widened by a day, since an offset moves a timestamp at most ±14 h);
/// the exact UTC day is computed in memory.
/// </remarks>
internal sealed class EfDiaryRepository : IDiaryRepository
{
    private const string DayFormat = "yyyy-MM-dd";

    private static readonly string UserChat = SessionEventType.UserChat.Value;

    private readonly AppDbContext _dbContext;

    public EfDiaryRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<DiaryEntry?> GetAsync(DiaryDate date, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(date);
        var entity = await _dbContext.DiaryEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Date == date.Value, cancellationToken);
        return entity is null
            ? null
            : DiaryEntry.Restore(date, entity.Content, PersistedTimestamp.Parse(entity.CreatedAt));
    }

    public async Task SaveAsync(DiaryEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        // FindAsync consults the change tracker (Local, incl. rows added earlier in this unit of work) before
        // querying, so a forced regeneration never tracks two instances of the same key.
        var entity = await _dbContext.DiaryEntries.FindAsync([entry.Date.Value], cancellationToken);
        if (entity is null)
        {
            entity = new DiaryEntryEntity { Date = entry.Date.Value };
            _dbContext.DiaryEntries.Add(entity);
        }

        entity.Content = entry.Content;
        entity.CreatedAt = PersistedTimestamp.Format(entry.CreatedAt);
    }

    public async Task<IReadOnlyList<DiaryDate>> GetActiveDatesAsync(DateOnly before, CancellationToken cancellationToken = default)
    {
        // A text day ≥ 'before + 1' is at least 'before' in UTC, so it can never qualify.
        var upperBound = Day(before.AddDays(1));
        var timestamps = await _dbContext.SessionEvents
            .AsNoTracking()
            .Where(e => e.EventType == UserChat && string.Compare(e.Timestamp, upperBound) < 0)
            .Select(e => e.Timestamp)
            .ToListAsync(cancellationToken);

        return timestamps
            .Select(UtcDay)
            .OfType<DateOnly>()
            .Where(day => day < before)
            .Distinct()
            .Order()
            .Select(DiaryDate.From)
            .ToList();
    }

    public async Task<DiaryDayActivity?> GetDayActivityAsync(DiaryDate date, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(date);

        var lowerBound = Day(date.Date.AddDays(-1));
        var upperBound = Day(date.Date.AddDays(2));
        var rows = await _dbContext.SessionEvents
            .AsNoTracking()
            .Where(e => e.EventType == UserChat
                        && string.Compare(e.Timestamp, lowerBound) >= 0
                        && string.Compare(e.Timestamp, upperBound) < 0)
            .Select(e => new { e.Id, e.Timestamp, e.Content, e.Mood })
            .ToListAsync(cancellationToken);

        var prompts = rows
            .Select(r => (Row: r, Parsed: PersistedTimestamp.TryParse(r.Timestamp, out var utc), Utc: utc))
            .Where(x => x.Parsed
                        && DateOnly.FromDateTime(x.Utc.UtcDateTime) == date.Date
                        && !string.IsNullOrWhiteSpace(x.Row.Content))
            .OrderBy(x => x.Utc)
            .ThenBy(x => x.Row.Id)
            .Select(x => DiaryPromptRecord.Create(x.Row.Content, ToMood(x.Row.Mood), x.Utc))
            .ToList();

        return prompts.Count == 0 ? null : DiaryDayActivity.Create(date, prompts);
    }

    private static string Day(DateOnly day) => day.ToString(DayFormat, CultureInfo.InvariantCulture);

    private static DateOnly? UtcDay(string timestamp) =>
        PersistedTimestamp.TryParse(timestamp, out var utc) ? DateOnly.FromDateTime(utc.UtcDateTime) : null;

    /// <summary>Null, blank and unknown (legacy) moods all map to <see cref="Mood.Normal"/>; never throws.</summary>
    private static Mood ToMood(string? value) =>
        Mood.TryFrom(value, out var mood) ? mood! : Mood.Normal;
}
