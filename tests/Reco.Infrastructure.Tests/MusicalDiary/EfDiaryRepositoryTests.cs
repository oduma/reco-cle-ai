// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #42, Epic #2 FR-4.4):
//
//   internal sealed class EfDiaryRepository(AppDbContext dbContext) : IDiaryRepository
//
//   * GetAsync: AsNoTracking lookup of diary_entries by date.Value, rehydrated with DiaryEntry.Restore
//     (no domain events); null when missing. created_at is parsed as ISO 8601 (no offset = UTC).
//   * SaveAsync: inserts, or replaces content/created_at of the row for the same date — also when that
//     row is already tracked by the context (e.g. saved twice in one unit of work). Never calls
//     SaveChangesAsync; IUnitOfWork commits. created_at is stored as round-trip "O" UTC.
//   * GetActiveDatesAsync(before): every UTC day (SQLite DATE(timestamp) semantics, offsets honoured,
//     offset-less legacy rows are UTC, unparsable rows ignored) with at least one 'user-chat' event,
//     across ALL prompt sets and including evicted (is_active = 0) rows; strictly < before; distinct;
//     ascending.
//   * GetDayActivityAsync(date): the 'user-chat' events of that UTC day (any prompt set, evicted
//     included) in chronological order; blank content skipped; null/blank/unknown moods → Mood.Normal;
//     null when the day has no usable prompt.
//
// Runs against a migrated temp SQLite file.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.EntityFrameworkCore;
using Reco.Domain.MusicalDiary;
using Reco.Domain.Recommendations;
using Reco.Infrastructure.MusicalDiary;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;
using Reco.Infrastructure.Tests.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.MusicalDiary;

public sealed class EfDiaryRepositoryTests : SqliteTestDatabase
{
    private const string UserChat = "user-chat";

    private static readonly DateOnly Today = new(2026, 12, 1);
    private static readonly DiaryDate Nov20 = DiaryDate.From(new DateOnly(2026, 11, 20));
    private static readonly DateTimeOffset GeneratedAt = new(2026, 12, 1, 10, 30, 0, TimeSpan.Zero);
    private const string GeneratedAtText = "2026-12-01T10:30:00.0000000Z";

    private static EfDiaryRepository CreateRepository(AppDbContext db) => new(db);

    private static DiaryEntry NewEntry(DiaryDate date, string content, DateTimeOffset createdAt) =>
        DiaryEntry.Create(date, content, Today, createdAt, wasForcedRegeneration: false);

    private sealed record Event(
        string Timestamp,
        string? Content = "a prompt",
        string EventType = UserChat,
        string? Mood = null,
        bool Evicted = false,
        string PromptSetName = "Default");

    /// <summary>
    /// Inserts session events. is_active has HasDefaultValue(1) with CLR sentinel 0, so EF omits an explicit 0
    /// on INSERT; evicted rows are therefore flipped to 0 with a follow-up UPDATE.
    /// </summary>
    private async Task ArrangeEventsAsync(params Event[] events)
    {
        await using var db = CreateContext();
        var rows = events.Select(e => (Event: e, Entity: new SessionEventEntity
        {
            EventType = e.EventType,
            Timestamp = e.Timestamp,
            Content = e.Content,
            Mood = e.Mood,
            PromptSetName = e.PromptSetName,
        })).ToList();
        db.SessionEvents.AddRange(rows.Select(r => r.Entity));
        await db.SaveChangesAsync();

        foreach (var row in rows.Where(r => r.Event.Evicted))
        {
            row.Entity.IsActive = 0;
        }
        await db.SaveChangesAsync();
    }

    private Task ArrangeDiaryRowAsync(string date, string content, string createdAt) =>
        ArrangeAsync(db => db.DiaryEntries.Add(new DiaryEntryEntity { Date = date, Content = content, CreatedAt = createdAt }));

    private Task<List<DiaryEntryEntity>> StoredDiaryRowsAsync() =>
        WithContextAsync(db => db.DiaryEntries.AsNoTracking().OrderBy(e => e.Date).ToListAsync());

    private async Task<IReadOnlyList<DiaryDate>> ActiveDatesAsync(DateOnly before)
    {
        await using var db = CreateContext();
        return await CreateRepository(db).GetActiveDatesAsync(before);
    }

    private async Task<DiaryDayActivity?> DayActivityAsync(DiaryDate date)
    {
        await using var db = CreateContext();
        return await CreateRepository(db).GetDayActivityAsync(date);
    }

    private static string[] Values(IEnumerable<DiaryDate> dates) => dates.Select(d => d.Value).ToArray();

    // ── Guards ────────────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_RejectsNullContext()
    {
        var act = () => new EfDiaryRepository(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("dbContext");
    }

    [Fact]
    public async Task NullArguments_AreRejected()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.Invoking(r => r.GetAsync(null!)).Should().ThrowAsync<ArgumentNullException>().WithParameterName("date");
        await repository.Invoking(r => r.SaveAsync(null!)).Should().ThrowAsync<ArgumentNullException>().WithParameterName("entry");
        await repository.Invoking(r => r.GetDayActivityAsync(null!)).Should().ThrowAsync<ArgumentNullException>().WithParameterName("date");
    }

    // ── GetAsync / SaveAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task GetAsync_ReturnsNull_WhenNoEntryExists()
    {
        await ArrangeDiaryRowAsync("2026-11-19", "another day", GeneratedAtText);
        await using var db = CreateContext();

        (await CreateRepository(db).GetAsync(Nov20)).Should().BeNull();
    }

    [Fact]
    public async Task SaveAsync_StagesTheInsert_AndTheUnitOfWorkCommitsIt()
    {
        await using (var db = CreateContext())
        {
            await CreateRepository(db).SaveAsync(NewEntry(Nov20, "  Dear diary, jazz all day.  ", GeneratedAt.ToOffset(TimeSpan.FromHours(2))));

            (await StoredDiaryRowsAsync()).Should().BeEmpty("the repository never commits on its own");
            await db.SaveChangesAsync();
        }

        var row = (await StoredDiaryRowsAsync()).Should().ContainSingle().Which;
        row.Date.Should().Be("2026-11-20");
        row.Content.Should().Be("Dear diary, jazz all day.");
        row.CreatedAt.Should().Be(GeneratedAtText);
    }

    [Fact]
    public async Task SaveThenGet_RoundTripsTheEntry_WithoutDomainEvents()
    {
        await using (var db = CreateContext())
        {
            await CreateRepository(db).SaveAsync(NewEntry(Nov20, "Dear diary.", GeneratedAt));
            await db.SaveChangesAsync();
        }

        await using var readDb = CreateContext();
        var entry = await CreateRepository(readDb).GetAsync(Nov20);

        entry.Should().NotBeNull();
        entry!.Date.Should().Be(Nov20);
        entry.Content.Should().Be("Dear diary.");
        entry.CreatedAt.Should().Be(GeneratedAt);
        entry.DomainEvents.Should().BeEmpty();
        readDb.ChangeTracker.Entries().Should().BeEmpty("reads are AsNoTracking");
    }

    [Fact]
    public async Task GetAsync_ParsesLegacyCreatedAtValues_AsUtc()
    {
        await ArrangeDiaryRowAsync("2026-11-20", "offset row", "2026-12-01T12:30:00+02:00");
        await ArrangeDiaryRowAsync("2026-11-21", "sqlite now row", "2026-12-01 10:30:00");
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        (await repository.GetAsync(Nov20))!.CreatedAt.Should().Be(GeneratedAt);
        (await repository.GetAsync(DiaryDate.Parse("2026-11-21")))!.CreatedAt.Should().Be(GeneratedAt);
    }

    [Fact]
    public async Task SaveAsync_ReplacesTheExistingRowForTheSameDate()
    {
        await ArrangeDiaryRowAsync("2026-11-20", "old entry", "2026-11-21T08:00:00.0000000Z");
        await ArrangeDiaryRowAsync("2026-11-19", "untouched", "2026-11-20T08:00:00.0000000Z");

        await using (var db = CreateContext())
        {
            await CreateRepository(db).SaveAsync(NewEntry(Nov20, "regenerated entry", GeneratedAt));
            await db.SaveChangesAsync();
        }

        var rows = await StoredDiaryRowsAsync();
        rows.Select(r => (r.Date, r.Content, r.CreatedAt)).Should().Equal(
            ("2026-11-19", "untouched", "2026-11-20T08:00:00.0000000Z"),
            ("2026-11-20", "regenerated entry", GeneratedAtText));
    }

    [Fact]
    public async Task SaveAsync_Twice_InOneUnitOfWork_KeepsOnlyTheLastEntry()
    {
        await using (var db = CreateContext())
        {
            var repository = CreateRepository(db);
            await repository.SaveAsync(NewEntry(Nov20, "first draft", GeneratedAt.AddMinutes(-5)));
            await repository.SaveAsync(NewEntry(Nov20, "second draft", GeneratedAt));
            await db.SaveChangesAsync();
        }

        var row = (await StoredDiaryRowsAsync()).Should().ContainSingle().Which;
        (row.Content, row.CreatedAt).Should().Be(("second draft", GeneratedAtText));
    }

    [Fact]
    public async Task SaveAsync_UpdatesARowTheContextAlreadyTracks()
    {
        await ArrangeDiaryRowAsync("2026-11-20", "old entry", "2026-11-21T08:00:00.0000000Z");

        await using (var db = CreateContext())
        {
            var tracked = await db.DiaryEntries.SingleAsync(); // tracked by this context
            await CreateRepository(db).SaveAsync(NewEntry(Nov20, "regenerated entry", GeneratedAt));

            tracked.Content.Should().Be("regenerated entry");
            await db.SaveChangesAsync();
        }

        var row = (await StoredDiaryRowsAsync()).Should().ContainSingle().Which;
        (row.Content, row.CreatedAt).Should().Be(("regenerated entry", GeneratedAtText));
    }

    // ── GetActiveDatesAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task GetActiveDatesAsync_ReturnsEmpty_WhenThereIsNoActivity()
    {
        (await ActiveDatesAsync(Today)).Should().BeEmpty();
    }

    [Fact]
    public async Task GetActiveDatesAsync_ReturnsDistinctAscendingUtcDays_StrictlyBefore()
    {
        await ArrangeEventsAsync(
            new Event("2026-11-25T09:00:00.0000000Z"),                              // 11-25
            new Event("2026-11-25T21:00:00.0000000Z", PromptSetName: "Jazz Lab"),  // 11-25 duplicate, other set
            new Event("2026-11-10T09:00:00.0000000Z", Evicted: true),              // 11-10 evicted
            new Event("2026-11-20T01:00:00+02:00"),                                 // 11-19 23:00 UTC
            new Event("2026-11-15 08:00:00"),                                       // legacy, no offset → UTC 11-15
            new Event("2026-11-30T23:30:00-03:00"),                                 // 12-01 02:30 UTC → not before today
            new Event("2026-12-01T00:30:00+02:00"),                                 // 11-30 22:30 UTC → included
            new Event("2026-12-01T08:00:00.0000000Z"),                              // today → excluded
            new Event("2026-12-05T08:00:00.0000000Z"),                              // future → excluded
            new Event("2026-11-05T09:00:00.0000000Z", EventType: "ai-reply"),      // not a user prompt
            new Event("2026-11-06T09:00:00.0000000Z", EventType: "track-added"),   // not a user prompt
            new Event("not-a-timestamp"),                                           // DATE() → NULL, ignored
            new Event("2026-11-01Tgarbage"));                                       // in the text range, DATE() → NULL

        (await WithContextAsync(db => db.SessionEvents.CountAsync(e => e.IsActive == 0)))
            .Should().Be(1, "the evicted row must really be stored with is_active = 0");

        Values(await ActiveDatesAsync(Today)).Should().Equal(
            "2026-11-10", "2026-11-15", "2026-11-19", "2026-11-25", "2026-11-30");
    }

    [Fact]
    public async Task GetActiveDatesAsync_IncludesTheDayJustBefore_AndExcludesTheBoundaryDay()
    {
        await ArrangeEventsAsync(
            new Event("2026-11-24T23:59:59.9990000Z"),
            new Event("2026-11-25T00:00:00.0000000Z"));

        Values(await ActiveDatesAsync(new DateOnly(2026, 11, 25))).Should().Equal("2026-11-24");
    }

    // ── GetDayActivityAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task GetDayActivityAsync_ReturnsNull_ForAnEmptyDay()
    {
        await ArrangeEventsAsync(
            new Event("2026-11-19T12:00:00.0000000Z", "the day before"),
            new Event("2026-11-21T12:00:00.0000000Z", "the day after"));

        (await DayActivityAsync(Nov20)).Should().BeNull();
    }

    [Fact]
    public async Task GetDayActivityAsync_ReturnsNull_WhenTheDayHasNoUsablePrompt()
    {
        await ArrangeEventsAsync(
            new Event("2026-11-20T08:00:00.0000000Z", Content: null),
            new Event("2026-11-20T09:00:00.0000000Z", Content: ""),
            new Event("2026-11-20T10:00:00.0000000Z", Content: "   "),
            new Event("2026-11-20T11:00:00.0000000Z", "an AI reply", EventType: "ai-reply"),
            new Event("2026-11-20T12:00:00.0000000Z", "a YouTube click", EventType: "track-youtube"));

        (await DayActivityAsync(Nov20)).Should().BeNull();
    }

    [Fact]
    public async Task GetDayActivityAsync_ReturnsTheDaysPrompts_InChronologicalOrder()
    {
        await ArrangeEventsAsync(
            new Event("2026-11-20T18:00:00.0000000Z", "  evening prompt  ", Mood: "Poetic", PromptSetName: "Jazz Lab"),
            new Event("2026-11-21T01:00:00+02:00", "late night (UTC 11-20 23:00)", Mood: "noir"),
            new Event("2026-11-20 06:00:00", "legacy morning prompt", Mood: null, Evicted: true),
            new Event("2026-11-20T12:00:00+02:00", "noon local (UTC 10:00)", Mood: "   "),
            new Event("2026-11-20T11:00:00.0000000Z", "unknown mood", Mood: "melancholic"),
            new Event("2026-11-20T11:30:00.0000000Z", Content: "  ", Mood: "poetic"),       // blank → skipped
            new Event("2026-11-20T12:30:00.0000000Z", "AI reply", EventType: "ai-reply"),   // not a user prompt
            new Event("2026-11-20T01:00:00+02:00", "UTC 11-19 23:00"),                      // previous UTC day
            new Event("2026-11-20T23:30:00-03:00", "UTC 11-21 02:30"),                      // next UTC day
            new Event("2026-11-20Tgarbage", "unparsable timestamp"));                       // DATE() → NULL

        var activity = await DayActivityAsync(Nov20);

        activity.Should().NotBeNull();
        activity!.Date.Should().Be(Nov20);
        activity.Prompts.Select(p => (p.Prompt, p.Mood, p.Timestamp)).Should().Equal(
            ("legacy morning prompt", Mood.Normal, new DateTimeOffset(2026, 11, 20, 6, 0, 0, TimeSpan.Zero)),
            ("noon local (UTC 10:00)", Mood.Normal, new DateTimeOffset(2026, 11, 20, 10, 0, 0, TimeSpan.Zero)),
            ("unknown mood", Mood.Normal, new DateTimeOffset(2026, 11, 20, 11, 0, 0, TimeSpan.Zero)),
            ("evening prompt", Mood.Poetic, new DateTimeOffset(2026, 11, 20, 18, 0, 0, TimeSpan.Zero)),
            ("late night (UTC 11-20 23:00)", Mood.Noir, new DateTimeOffset(2026, 11, 20, 23, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task GetDayActivityAsync_MapsAnEmptyMood_ToNormal()
    {
        await ArrangeEventsAsync(new Event("2026-11-20T08:00:00.0000000Z", "empty mood", Mood: ""));

        var prompt = (await DayActivityAsync(Nov20))!.Prompts.Should().ContainSingle().Which;

        prompt.Mood.Should().Be(Mood.Normal);
    }
}
