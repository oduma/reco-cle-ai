// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #41, Epic #2 FR-4.3):
//
//   internal sealed class EfPromptSetRepository(AppDbContext dbContext) : IPromptSetRepository
//
//   * Reads are AsNoTracking and map rows via PromptSet.Create (no domain events);
//     GetAll is ordered by name; GetByName is case-insensitive (SQLite NOCASE).
//   * Timestamps are parsed invariantly assuming UTC (the Phase 21 migration writes
//     datetime('now')); unparsable values map to DateTimeOffset.UnixEpoch and an updated_at
//     earlier than created_at is clamped to created_at so legacy rows always load.
//   * AddAsync flushes immediately and returns the SQLite autoincrement id (use_session = 0
//     is persisted faithfully despite the column's DEFAULT 1).
//   * UpdateAsync / DeleteAsync never save — IUnitOfWork commits. UpdateAsync of a missing id
//     throws PromptSetNotFoundException; DeleteAsync of a missing id is a no-op.
//
// Runs against a migrated temp SQLite file (the Phase 21 migration seeds the "Default" set).
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.EntityFrameworkCore;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;
using Reco.Infrastructure.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.SettingsAndPrompts;

public sealed class EfPromptSetRepositoryTests : SqliteTestDatabase
{
    private static readonly DateTimeOffset Created = new(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Later = new(2026, 12, 1, 9, 15, 0, TimeSpan.Zero);

    private static PromptSet NewSet(string name, bool useSession = true, string template = "Recommend {minTracks}-{maxTracks}") =>
        PromptSet.Create(0, PromptSetName.Create(name), useSession, PromptTemplate.Create(template), Created);

    private Task<List<PromptSetEntity>> StoredSetsAsync() =>
        WithContextAsync(db => db.PromptSets.AsNoTracking().OrderBy(p => p.Id).ToListAsync());

    private async Task<int> ArrangeSetAsync(string name, int useSession, string prompt, string createdAt, string updatedAt)
    {
        var entity = new PromptSetEntity
        {
            Name = name,
            UseSession = useSession,
            RecommendationPrompt = prompt,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
        };
        await using var db = CreateContext();
        var entry = db.PromptSets.Add(entity);
        await db.SaveChangesAsync();
        if (useSession != 1)
        {
            // The column default (1) wins over the CLR sentinel 0 on INSERT; write the real value afterwards.
            entry.Property(p => p.UseSession).CurrentValue = useSession;
            entry.Property(p => p.UseSession).IsModified = true;
            await db.SaveChangesAsync();
        }
        return entity.Id;
    }

    // ── Guards ────────────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullContext_Throws()
    {
        var act = () => new EfPromptSetRepository(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("dbContext");
    }

    [Fact]
    public async Task Repository_ImplementsThePort()
    {
        await using var db = CreateContext();

        new EfPromptSetRepository(db).Should().BeAssignableTo<IPromptSetRepository>();
    }

    [Fact]
    public async Task AddAsync_NullPromptSet_Throws()
    {
        await using var db = CreateContext();

        var act = () => new EfPromptSetRepository(db).AddAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("promptSet");
    }

    [Fact]
    public async Task UpdateAsync_NullPromptSet_Throws()
    {
        await using var db = CreateContext();

        var act = () => new EfPromptSetRepository(db).UpdateAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("promptSet");
    }

    // ── AddAsync ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task AddAsync_FlushesImmediately_AndReturnsTheGeneratedId()
    {
        await using var db = CreateContext();
        var repository = new EfPromptSetRepository(db);

        var id = await repository.AddAsync(NewSet("Late Night", useSession: true, template: "Jazz {minTracks}"));

        id.Should().BePositive();
        var row = (await StoredSetsAsync()).Should().ContainSingle(p => p.Id == id).Which;
        row.Name.Should().Be("Late Night");
        row.UseSession.Should().Be(1);
        row.RecommendationPrompt.Should().Be("Jazz {minTracks}");
        row.CreatedAt.Should().Be("2026-11-30T08:00:00.0000000Z");
        row.UpdatedAt.Should().Be("2026-11-30T08:00:00.0000000Z");
    }

    [Fact]
    public async Task AddAsync_UseSessionFalse_IsPersistedAsZero_DespiteTheColumnDefault()
    {
        await using var db = CreateContext();

        var id = await new EfPromptSetRepository(db).AddAsync(NewSet("Stateless", useSession: false));

        (await StoredSetsAsync()).Single(p => p.Id == id).UseSession.Should().Be(0);
        await using var verify = CreateContext();
        (await new EfPromptSetRepository(verify).GetByIdAsync(id))!.UseSession.Should().BeFalse();
    }

    [Fact]
    public async Task AddAsync_UseSessionFalse_InsideACallerTransaction_JoinsItInsteadOfCommitting()
    {
        await using var db = CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var id = await new EfPromptSetRepository(db).AddAsync(NewSet("Joined", useSession: false));

        db.Database.CurrentTransaction.Should().BeSameAs(transaction);
        (await db.PromptSets.AsNoTracking().SingleAsync(p => p.Id == id)).UseSession.Should().Be(0);

        await transaction.RollbackAsync();

        (await StoredSetsAsync()).Should().NotContain(p => p.Id == id, "the caller's rollback must undo the insert");
    }

    [Fact]
    public async Task AddAsync_EmptyTemplate_IsPersistedVerbatim()
    {
        await using var db = CreateContext();

        var id = await new EfPromptSetRepository(db).AddAsync(NewSet("Blank", template: ""));

        (await StoredSetsAsync()).Single(p => p.Id == id).RecommendationPrompt.Should().BeEmpty();
    }

    [Fact]
    public async Task AddAsync_TwoSets_GetDistinctIncreasingIds()
    {
        await using var db = CreateContext();
        var repository = new EfPromptSetRepository(db);

        var first = await repository.AddAsync(NewSet("One"));
        var second = await repository.AddAsync(NewSet("Two", useSession: false));

        second.Should().BeGreaterThan(first);
        (await StoredSetsAsync()).Select(p => p.Name).Should().Equal("Default", "One", "Two");
    }

    [Fact]
    public async Task AddAsync_KeepsTheOriginalTimestamps()
    {
        var set = PromptSet.Create(0, PromptSetName.Create("Stamped"), true, PromptTemplate.Create("t"),
            new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.FromHours(3)),
            new DateTimeOffset(2026, 6, 2, 12, 0, 0, TimeSpan.Zero));
        await using var db = CreateContext();

        var id = await new EfPromptSetRepository(db).AddAsync(set);

        var row = (await StoredSetsAsync()).Single(p => p.Id == id);
        row.CreatedAt.Should().Be("2026-06-01T09:00:00.0000000Z");
        row.UpdatedAt.Should().Be("2026-06-02T12:00:00.0000000Z");
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ReturnsEverySetOrderedByName_WithoutTrackingOrEvents()
    {
        await ArrangeSetAsync("Zen", 0, "z", "2026-01-01T00:00:00.0000000Z", "2026-01-02T00:00:00.0000000Z");
        await ArrangeSetAsync("Ambient", 1, "a", "2026-01-01T00:00:00.0000000Z", "2026-01-01T00:00:00.0000000Z");
        await using var db = CreateContext();

        var result = await new EfPromptSetRepository(db).GetAllAsync();

        result.Select(p => p.Name.Value).Should().Equal("Ambient", "Default", "Zen");
        var zen = result.Single(p => p.Name.Value == "Zen");
        zen.Id.Should().BePositive();
        zen.UseSession.Should().BeFalse();
        zen.Template.Text.Should().Be("z");
        zen.CreatedAt.Should().Be(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        zen.UpdatedAt.Should().Be(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero));
        result.Single(p => p.Name.Value == "Ambient").UseSession.Should().BeTrue();
        result.Should().AllSatisfy(p => p.DomainEvents.Should().BeEmpty());
        db.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_MigrationSeededDefault_LoadsWithSqliteDatetimeNowTimestamps()
    {
        await using var db = CreateContext();

        var result = await new EfPromptSetRepository(db).GetAllAsync();

        var set = result.Should().ContainSingle().Which;
        set.Name.Should().Be(PromptSetName.Default);
        set.UseSession.Should().BeTrue();
        set.Template.Text.Should().BeEmpty();
        set.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
        set.CreatedAt.Should().BeAfter(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        set.UpdatedAt.Should().BeOnOrAfter(set.CreatedAt);
    }

    [Fact]
    public async Task GetAllAsync_UnparsableTimestamps_FallBackToUnixEpoch()
    {
        await ArrangeSetAsync("Broken", 1, "p", "garbage", "also garbage");
        await using var db = CreateContext();

        var set = (await new EfPromptSetRepository(db).GetAllAsync()).Single(p => p.Name.Value == "Broken");

        set.CreatedAt.Should().Be(DateTimeOffset.UnixEpoch);
        set.UpdatedAt.Should().Be(DateTimeOffset.UnixEpoch);
    }

    [Fact]
    public async Task GetAllAsync_UpdatedAtEarlierThanCreatedAt_IsClampedToCreatedAt()
    {
        await ArrangeSetAsync("Skewed", 1, "p", "2026-05-05T05:05:05.0000000Z", "not-a-date");
        await using var db = CreateContext();

        var set = (await new EfPromptSetRepository(db).GetAllAsync()).Single(p => p.Name.Value == "Skewed");

        set.CreatedAt.Should().Be(new DateTimeOffset(2026, 5, 5, 5, 5, 5, TimeSpan.Zero));
        set.UpdatedAt.Should().Be(set.CreatedAt);
    }

    // ── GetByIdAsync ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_Existing_ReturnsTheMappedSet_WithoutTracking()
    {
        var id = await ArrangeSetAsync("Focus", 0, "deep work", "2026-02-02T02:02:02.0000000Z", "2026-02-03T02:02:02.0000000Z");
        await using var db = CreateContext();

        var set = await new EfPromptSetRepository(db).GetByIdAsync(id);

        set.Should().NotBeNull();
        set!.Id.Should().Be(id);
        set.Name.Value.Should().Be("Focus");
        set.UseSession.Should().BeFalse();
        set.Template.Text.Should().Be("deep work");
        set.UpdatedAt.Should().Be(new DateTimeOffset(2026, 2, 3, 2, 2, 2, TimeSpan.Zero));
        db.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task GetByIdAsync_Missing_ReturnsNull()
    {
        await using var db = CreateContext();

        (await new EfPromptSetRepository(db).GetByIdAsync(9999)).Should().BeNull();
    }

    // ── GetByNameAsync ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByNameAsync_IsCaseInsensitive_AndKeepsTheStoredSpelling()
    {
        var id = await ArrangeSetAsync("Late Night", 1, "p", "2026-02-02T02:02:02.0000000Z", "2026-02-02T02:02:02.0000000Z");
        await using var db = CreateContext();

        var set = await new EfPromptSetRepository(db).GetByNameAsync(PromptSetName.Create("  LATE night "));

        set!.Id.Should().Be(id);
        set.Name.Value.Should().Be("Late Night");
        db.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task GetByNameAsync_Missing_ReturnsNull()
    {
        await using var db = CreateContext();

        (await new EfPromptSetRepository(db).GetByNameAsync(PromptSetName.Create("Nope"))).Should().BeNull();
    }

    [Fact]
    public async Task GetByNameAsync_NullName_Throws()
    {
        await using var db = CreateContext();

        var act = () => new EfPromptSetRepository(db).GetByNameAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("name");
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_PersistsEveryEditableField_OnlyWhenTheUnitOfWorkCommits()
    {
        var id = await ArrangeSetAsync("Old", 1, "old prompt", "2026-11-30T08:00:00.0000000Z", "2026-11-30T08:00:00.0000000Z");
        await using var db = CreateContext();
        var repository = new EfPromptSetRepository(db);
        var set = (await repository.GetByIdAsync(id))!;

        set.Update(PromptSetName.Create("New"), useSession: false, PromptTemplate.Create("new prompt"), Later);
        await repository.UpdateAsync(set);

        (await StoredSetsAsync()).Single(p => p.Id == id).Name.Should().Be("Old", "the repository must not save");

        await new UnitOfWork(db).SaveChangesAsync();

        var row = (await StoredSetsAsync()).Single(p => p.Id == id);
        row.Name.Should().Be("New");
        row.UseSession.Should().Be(0);
        row.RecommendationPrompt.Should().Be("new prompt");
        row.CreatedAt.Should().Be("2026-11-30T08:00:00.0000000Z");
        row.UpdatedAt.Should().Be("2026-12-01T09:15:00.0000000Z");
    }

    [Fact]
    public async Task UpdateAsync_SetAddedInTheSameContext_UpdatesTheTrackedEntity()
    {
        await using var db = CreateContext();
        var repository = new EfPromptSetRepository(db);
        var id = await repository.AddAsync(NewSet("Fresh"));
        var set = (await repository.GetByIdAsync(id))!;

        set.Update(PromptSetName.Create("FRESH"), useSession: true, PromptTemplate.Create("renamed"), Later);
        await repository.UpdateAsync(set);
        await new UnitOfWork(db).SaveChangesAsync();

        var row = (await StoredSetsAsync()).Single(p => p.Id == id);
        row.Name.Should().Be("FRESH");
        row.RecommendationPrompt.Should().Be("renamed");
    }

    [Fact]
    public async Task UpdateAsync_MissingId_ThrowsPromptSetNotFoundException()
    {
        await using var db = CreateContext();
        var ghost = PromptSet.Create(4242, PromptSetName.Create("Ghost"), true, PromptTemplate.Create("t"), Created);

        var act = () => new EfPromptSetRepository(db).UpdateAsync(ghost);

        await act.Should().ThrowAsync<PromptSetNotFoundException>().WithMessage("*4242*");
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_Existing_IsRemovedOnlyWhenTheUnitOfWorkCommits()
    {
        var id = await ArrangeSetAsync("Doomed", 1, "p", "2026-02-02T02:02:02.0000000Z", "2026-02-02T02:02:02.0000000Z");
        await using var db = CreateContext();

        await new EfPromptSetRepository(db).DeleteAsync(id);

        (await StoredSetsAsync()).Should().Contain(p => p.Id == id, "the repository must not save");

        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredSetsAsync()).Should().NotContain(p => p.Id == id);
    }

    [Fact]
    public async Task DeleteAsync_MissingId_IsANoOp()
    {
        await using var db = CreateContext();

        await new EfPromptSetRepository(db).DeleteAsync(9999);
        var affected = await new UnitOfWork(db).SaveChangesAsync();

        affected.Should().Be(0);
        (await StoredSetsAsync()).Select(p => p.Name).Should().Equal("Default");
    }

    [Fact]
    public async Task DeleteAsync_SameIdTwiceInOneUnitOfWork_DoesNotCollide()
    {
        var id = await ArrangeSetAsync("Twice", 1, "p", "2026-02-02T02:02:02.0000000Z", "2026-02-02T02:02:02.0000000Z");
        await using var db = CreateContext();
        var repository = new EfPromptSetRepository(db);

        await repository.DeleteAsync(id);
        await repository.DeleteAsync(id);
        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredSetsAsync()).Should().NotContain(p => p.Id == id);
    }
}
