// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #51, Epic #3 FR-3.3, AC-5):
//
//   internal sealed class EfRecommendationHistoryRepository(AppDbContext dbContext)
//       : IRecommendationHistoryRepository
//
//   * EF Core LINQ only over recommendation_history; stored format unchanged from the legacy ADO.NET
//     repository: artist/title/album TEXT and recorded_at as a round-trip ("O") UTC string. RecordedAt is the
//     entry's own timestamp (RecommendationHistoryEntry carries it).
//   * AppendAsync only stages rows (in order); an empty sequence is a no-op. TrimAsync only stages deletes.
//     Both are committed by a single IUnitOfWork.SaveChangesAsync.
//   * GetRecentAsync(limit): limit <= 0 → []; otherwise committed rows newest first by id DESC, skipping
//     malformed rows (blank artist/title). An unparsable recorded_at maps to the Unix epoch (row still loads).
//   * TrimAsync(maxRows) keeps the newest Math.Max(0, maxRows) rows, counting rows staged by AppendAsync in the
//     same context as the newest. When the staged rows alone exceed maxRows the oldest staged rows are dropped.
//   * The history is never touched by the session-memory bust (ISessionHistoryRepository.DeactivateAllAsync).
//
// Runs against a temp SQLite file migrated with the real migrations. Legacy rows are written with the exact
// INSERT statement of the legacy repository.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Reco.Application.Common.Abstractions;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;
using Reco.Infrastructure.Recommendations;
using Reco.Infrastructure.SessionHistory;
using Reco.Infrastructure.Tests.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.Recommendations;

public sealed class EfRecommendationHistoryRepositoryTests : SqliteTestDatabase
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 30, 0, TimeSpan.Zero);

    private static RecommendationHistoryEntry Entry(string title, string artist = "Artist", string? album = null, DateTimeOffset? at = null) =>
        RecommendationHistoryEntry.Create(0, TrackIdentity.Create(title, artist, album), at ?? Now);

    private static IEnumerable<RecommendationHistoryEntry> Entries(params string[] titles) =>
        titles.Select(t => Entry(t));

    private Task<List<RecommendationHistoryEntity>> ReadRowsAsync() =>
        WithContextAsync(db => db.RecommendationHistory.AsNoTracking().OrderBy(e => e.Id).ToListAsync());

    private async Task<List<string>> ReadTitlesAsync() => (await ReadRowsAsync()).Select(r => r.Title).ToList();

    /// <summary>Commits <paramref name="titles"/> (oldest first) through the repository in their own context.</summary>
    private async Task SeedAsync(params string[] titles)
    {
        await using var db = CreateContext();
        await new EfRecommendationHistoryRepository(db).AppendAsync(Entries(titles));
        await db.SaveChangesAsync();
    }

    /// <summary>The exact INSERT of the legacy ADO.NET repository.</summary>
    private async Task InsertLegacyAsync(string artist, string title, string? album, string recordedAt)
    {
        await using var connection = new SqliteConnection($"Data Source={DbPath};Pooling=False");
        await connection.OpenAsync();
        await using var insert = connection.CreateCommand();
        insert.CommandText = """
            INSERT INTO recommendation_history (artist, title, album, recorded_at)
            VALUES ($artist, $title, $album, $ts);
            """;
        insert.Parameters.AddWithValue("$artist", artist);
        insert.Parameters.AddWithValue("$title", title);
        insert.Parameters.AddWithValue("$album", (object?)album ?? DBNull.Value);
        insert.Parameters.AddWithValue("$ts", recordedAt);
        await insert.ExecuteNonQueryAsync();
    }

    // ── constructor / guards ────────────────────────────────────────────────

    [Fact]
    public void Constructor_RejectsANullContext()
    {
        ((Action)(() => _ = new EfRecommendationHistoryRepository(null!))).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public async Task AppendAsync_RejectsANullSequence_AndNullItems_WithoutStagingAnything()
    {
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);

        await repository.Invoking(r => r.AppendAsync(null!)).Should().ThrowAsync<ArgumentNullException>();
        await repository.Invoking(r => r.AppendAsync([Entry("A"), null!])).Should().ThrowAsync<ArgumentNullException>();

        db.ChangeTracker.HasChanges().Should().BeFalse();
    }

    // ── AppendAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task AppendAsync_WithAnEmptySequence_IsANoOp()
    {
        await using var db = CreateContext();

        await new EfRecommendationHistoryRepository(db).AppendAsync([]);

        db.ChangeTracker.HasChanges().Should().BeFalse();
        await db.SaveChangesAsync();
        (await ReadRowsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task AppendAsync_OnlyStages_ThenPersistsInOrder_InTheLegacyFormat()
    {
        var plusTwo = new DateTimeOffset(2026, 12, 1, 12, 30, 0, TimeSpan.FromHours(2));
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);

        await repository.AppendAsync(
        [
            Entry("  First ", " Artist A ", " Album A ", plusTwo),
            Entry("Second", "Artist B"),
            Entry("Third", "Artist C", "   "),
        ]);

        (await ReadRowsAsync()).Should().BeEmpty("AppendAsync only stages; the unit of work commits");

        await db.SaveChangesAsync();

        var rows = await ReadRowsAsync();
        rows.Select(r => (r.Title, r.Artist, r.Album, r.RecordedAt)).Should().Equal(
            ("First", "Artist A", "Album A", "2026-12-01T10:30:00.0000000Z"),
            ("Second", "Artist B", (string?)null, "2026-12-01T10:30:00.0000000Z"),
            ("Third", "Artist C", (string?)null, "2026-12-01T10:30:00.0000000Z"));
        rows.Select(r => r.Id).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task AppendAsync_AcrossCalls_KeepsTheCallOrder()
    {
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);

        await repository.AppendAsync(Entries("A", "B"));
        await repository.AppendAsync(Entries("C"));
        await db.SaveChangesAsync();

        (await ReadTitlesAsync()).Should().Equal("A", "B", "C");
    }

    // ── GetRecentAsync ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task GetRecentAsync_WithANonPositiveLimit_ReturnsEmpty(int limit)
    {
        await SeedAsync("A", "B");
        await using var db = CreateContext();

        var recent = await new EfRecommendationHistoryRepository(db).GetRecentAsync(limit);

        recent.Should().BeEmpty();
    }

    [Fact]
    public async Task GetRecentAsync_ReturnsTheNewestFirst_LimitedToTheRequestedCount()
    {
        await SeedAsync("A", "B", "C", "D");
        await using var db = CreateContext();

        var recent = await new EfRecommendationHistoryRepository(db).GetRecentAsync(2);

        recent.Select(e => e.Track.Title).Should().Equal("D", "C");
    }

    [Fact]
    public async Task GetRecentAsync_WithALimitAboveTheRowCount_ReturnsEveryRow_AndRehydratesThem()
    {
        await using (var arrange = CreateContext())
        {
            await new EfRecommendationHistoryRepository(arrange).AppendAsync(
            [
                Entry("Old", "Artist A", "Album", Now.AddDays(-1)),
                Entry("New", "Artist B"),
            ]);
            await arrange.SaveChangesAsync();
        }

        var ids = (await ReadRowsAsync()).Select(r => r.Id).ToList();
        await using var db = CreateContext();

        var recent = await new EfRecommendationHistoryRepository(db).GetRecentAsync(100);

        recent.Should().HaveCount(2);
        recent[0].Id.Should().Be(ids[1]);
        recent[0].Track.Should().Be(TrackIdentity.Create("New", "Artist B"));
        recent[0].RecordedAt.Should().Be(Now);
        recent[1].Id.Should().Be(ids[0]);
        recent[1].Track.Should().Be(TrackIdentity.Create("Old", "Artist A", "Album"));
        recent[1].RecordedAt.Should().Be(Now.AddDays(-1));
        db.ChangeTracker.Entries().Should().BeEmpty("reads are AsNoTracking");
    }

    [Fact]
    public async Task GetRecentAsync_OrdersById_NotByRecordedAt()
    {
        await InsertLegacyAsync("X", "Inserted first, recorded later", null, "2026-12-02T00:00:00.0000000Z");
        await InsertLegacyAsync("X", "Inserted second, recorded earlier", null, "2026-01-01T00:00:00.0000000Z");
        await using var db = CreateContext();

        var recent = await new EfRecommendationHistoryRepository(db).GetRecentAsync(10);

        recent.Select(e => e.Track.Title).Should().Equal("Inserted second, recorded earlier", "Inserted first, recorded later");
    }

    [Fact]
    public async Task GetRecentAsync_IgnoresRowsStagedButNotCommitted()
    {
        await SeedAsync("Committed");
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);
        await repository.AppendAsync(Entries("Staged"));

        var recent = await repository.GetRecentAsync(10);

        recent.Select(e => e.Track.Title).Should().Equal("Committed");
    }

    [Fact]
    public async Task GetRecentAsync_SkipsMalformedRows_AndStillFillsTheLimitFromValidOnes()
    {
        await InsertLegacyAsync("Artist", "Valid 1", null, "2026-12-01T10:30:00.0000000Z");
        await InsertLegacyAsync("Artist", "Valid 2", null, "2026-12-01T10:30:00.0000000Z");
        await InsertLegacyAsync("", "Blank artist", null, "2026-12-01T10:30:00.0000000Z");
        await InsertLegacyAsync("Artist", "   ", null, "2026-12-01T10:30:00.0000000Z");
        await InsertLegacyAsync("   ", "Spaces artist", null, "2026-12-01T10:30:00.0000000Z");
        await using var db = CreateContext();

        var recent = await new EfRecommendationHistoryRepository(db).GetRecentAsync(2);

        recent.Select(e => e.Track.Title).Should().Equal("Valid 2", "Valid 1");
    }

    [Fact]
    public async Task GetRecentAsync_SkipsRowsWhoseFieldsAreOnlyNonSpaceWhitespace()
    {
        // SQLite's trim() strips spaces only, so these rows pass the query filter and are rejected by the Domain.
        await InsertLegacyAsync("Artist", "Valid", null, "2026-12-01T10:30:00.0000000Z");
        await InsertLegacyAsync("Artist", "\t", null, "2026-12-01T10:30:00.0000000Z");
        await InsertLegacyAsync("\n", "Title", null, "2026-12-01T10:30:00.0000000Z");
        await using var db = CreateContext();

        var recent = await new EfRecommendationHistoryRepository(db).GetRecentAsync(10);

        recent.Select(e => e.Track.Title).Should().Equal("Valid");
    }

    [Fact]
    public async Task GetRecentAsync_ReadsLegacyRows_InEveryStoredTimestampForm()
    {
        var legacyNow = new DateTimeOffset(2026, 5, 8, 11, 7, 34, TimeSpan.Zero);
        await InsertLegacyAsync("Queen", "Bohemian Rhapsody", null, legacyNow.UtcDateTime.ToString("O"));
        await InsertLegacyAsync("Queen", "Somebody to Love", "A Day at the Races", "2026-05-08 11:07:34");
        await InsertLegacyAsync("Queen", "Radio Ga Ga", "", "not-a-date");
        await using var db = CreateContext();

        var recent = await new EfRecommendationHistoryRepository(db).GetRecentAsync(10);

        recent.Select(e => (e.Track.Title, e.Track.Artist, e.Track.Album, e.RecordedAt)).Should().Equal(
            ("Radio Ga Ga", "Queen", (string?)null, DateTimeOffset.UnixEpoch),
            ("Somebody to Love", "Queen", "A Day at the Races", legacyNow),
            ("Bohemian Rhapsody", "Queen", (string?)null, legacyNow));
    }

    // ── TrimAsync ───────────────────────────────────────────────────────────

    [Theory]
    [InlineData(int.MinValue, new string[0])]
    [InlineData(-3, new string[0])]
    [InlineData(0, new string[0])]
    [InlineData(1, new[] { "E" })]
    [InlineData(3, new[] { "C", "D", "E" })]
    [InlineData(5, new[] { "A", "B", "C", "D", "E" })]
    [InlineData(8, new[] { "A", "B", "C", "D", "E" })]
    [InlineData(int.MaxValue, new[] { "A", "B", "C", "D", "E" })]
    public async Task TrimAsync_KeepsTheNewestMaxRows_WhenCommittedByTheUnitOfWork(int maxRows, string[] expected)
    {
        await SeedAsync("A", "B", "C", "D", "E");
        await using var db = CreateContext();

        await new EfRecommendationHistoryRepository(db).TrimAsync(maxRows);
        await new UnitOfWork(db).SaveChangesAsync();

        (await ReadTitlesAsync()).Should().Equal(expected);
    }

    [Fact]
    public async Task TrimAsync_OnlyStagesTheDeletes()
    {
        await SeedAsync("A", "B", "C");
        await using var db = CreateContext();

        await new EfRecommendationHistoryRepository(db).TrimAsync(1);

        (await ReadTitlesAsync()).Should().Equal("A", "B", "C");
        db.ChangeTracker.Entries<RecommendationHistoryEntity>().Should().HaveCount(2)
            .And.OnlyContain(e => e.State == EntityState.Deleted);
    }

    [Fact]
    public async Task TrimAsync_OnAnEmptyTable_StagesNothing()
    {
        await using var db = CreateContext();

        await new EfRecommendationHistoryRepository(db).TrimAsync(0);

        db.ChangeTracker.HasChanges().Should().BeFalse();
    }

    [Fact]
    public async Task AppendThenTrim_InOneUnitOfWork_CountsTheStagedRowsAsTheNewest()
    {
        await SeedAsync("A", "B", "C", "D", "E");
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);

        await repository.AppendAsync(Entries("F", "G", "H"));
        await repository.TrimAsync(4);
        await new UnitOfWork(db).SaveChangesAsync();

        (await ReadTitlesAsync()).Should().Equal("E", "F", "G", "H");
    }

    [Fact]
    public async Task AppendThenTrim_WithMaxRowsEqualToTheStagedCount_ReplacesEveryPersistedRow()
    {
        await SeedAsync("A", "B");
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);

        await repository.AppendAsync(Entries("C", "D"));
        await repository.TrimAsync(2);
        await new UnitOfWork(db).SaveChangesAsync();

        (await ReadTitlesAsync()).Should().Equal("C", "D");
    }

    [Fact]
    public async Task AppendThenTrim_WhenTheStagedRowsAloneExceedMaxRows_DropsTheOldestStagedRowsToo()
    {
        await SeedAsync("A", "B", "C");
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);

        await repository.AppendAsync(Entries("D", "E", "F", "G", "H"));
        await repository.TrimAsync(2);

        db.ChangeTracker.Entries<RecommendationHistoryEntity>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity.Title)
            .Should().BeEquivalentTo("G", "H");

        await new UnitOfWork(db).SaveChangesAsync();

        (await ReadTitlesAsync()).Should().Equal("G", "H");
    }

    [Fact]
    public async Task AppendThenTrimToZero_InOneUnitOfWork_LeavesTheTableEmpty()
    {
        await SeedAsync("A", "B");
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);

        await repository.AppendAsync(Entries("C", "D"));
        await repository.TrimAsync(0);
        await new UnitOfWork(db).SaveChangesAsync();

        (await ReadRowsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task TrimAsync_AfterAnEarlierCommitInTheSameContext_TreatsTheCommittedRowsAsPersisted()
    {
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);
        await repository.AppendAsync(Entries("A", "B", "C"));
        await db.SaveChangesAsync();

        await repository.AppendAsync(Entries("D"));
        await repository.TrimAsync(2);
        await db.SaveChangesAsync();

        (await ReadTitlesAsync()).Should().Equal("C", "D");
    }

    [Fact]
    public async Task TrimAsync_TwiceInOneUnitOfWork_AppliesTheTighterCap()
    {
        await SeedAsync("A", "B", "C", "D");
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);

        await repository.AppendAsync(Entries("E"));
        await repository.TrimAsync(4);
        await repository.AppendAsync(Entries("F"));
        await repository.TrimAsync(2);
        await new UnitOfWork(db).SaveChangesAsync();

        (await ReadTitlesAsync()).Should().Equal("E", "F");
    }

    [Fact]
    public async Task TrimAsync_DoesNotDeleteAppendedRowsThatAnotherCallerAlreadyDetached()
    {
        await SeedAsync("A");
        await using var db = CreateContext();
        var repository = new EfRecommendationHistoryRepository(db);
        await repository.AppendAsync(Entries("B", "C"));
        foreach (var entry in db.ChangeTracker.Entries<RecommendationHistoryEntity>().Where(e => e.Entity.Title == "C").ToList())
        {
            entry.State = EntityState.Detached;
        }

        await repository.TrimAsync(2);
        await db.SaveChangesAsync();

        (await ReadTitlesAsync()).Should().Equal("A", "B");
    }

    // ── survives the session-memory bust ────────────────────────────────────

    [Fact]
    public async Task History_SurvivesTheSessionMemoryBust()
    {
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(Now);
        await SeedAsync("A", "B");

        await using (var db = CreateContext())
        {
            var sessions = new EfSessionHistoryRepository(db, clock);
            await sessions.AddEventAsync(SessionEvent.CreateUserChat(0, Now, "Default", "hello"));
            await sessions.DeactivateAllAsync("Default");
            await new UnitOfWork(db).SaveChangesAsync();
        }

        await using var read = CreateContext();
        (await read.SessionEvents.AsNoTracking().SingleAsync()).IsActive.Should().Be(0);
        var recent = await new EfRecommendationHistoryRepository(read).GetRecentAsync(10);
        recent.Select(e => e.Track.Title).Should().Equal("B", "A");
    }
}
