// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #41, Epic #2 FR-4.1):
//
//   internal sealed class EfAppSettingsRepository(AppDbContext dbContext, IDateTimeProvider clock)
//       : IAppSettingsRepository
//
//   * Keys match case-insensitively (SQLite NOCASE in queries, OrdinalIgnoreCase in the change tracker);
//     the stored key keeps its original spelling.
//   * Reads are AsNoTracking and map updated_at with DateTimeOffset.TryParse (invariant, assume UTC);
//     unparsable legacy values map to DateTimeOffset.UnixEpoch.
//   * Writes store updated_at as round-trip "O" UTC ("...Z") and never call SaveChangesAsync —
//     IUnitOfWork commits. Repeated Upsert/Delete/Seed calls in one unit of work never collide.
//   * SeedDefaultsAsync inserts only missing keys (clock.UtcNow); WriteDefaultsAsync always upserts
//     app_setting_defaults (clock.UtcNow) and never touches app_settings.
//
// Runs against a migrated temp SQLite file (the Phase 21 migration seeds ACTIVE_PROMPT_SET_NAME).
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.EntityFrameworkCore;
using Reco.Application.Common.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;
using Reco.Infrastructure.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.SettingsAndPrompts;

public sealed class EfAppSettingsRepositoryTests : SqliteTestDatabase
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 30, 0, TimeSpan.Zero);
    private const string NowText = "2026-12-01T10:30:00.0000000Z";

    private static readonly SettingKey GeminiModel = SettingKey.Create(AppSettingKeys.GeminiModel);
    private static readonly SettingKey OllamaBaseUrl = SettingKey.Create(AppSettingKeys.OllamaBaseUrl);

    private static IDateTimeProvider Clock()
    {
        var clock = Substitute.For<IDateTimeProvider>();
        clock.UtcNow.Returns(Now);
        return clock;
    }

    private static EfAppSettingsRepository CreateRepository(AppDbContext db) => new(db, Clock());

    private static SettingKey Key(string value) => SettingKey.Create(value);

    private Task<List<AppSettingEntity>> StoredSettingsAsync() =>
        WithContextAsync(db => db.AppSettings.AsNoTracking().OrderBy(s => s.Key).ToListAsync());

    private Task<List<AppSettingDefaultEntity>> StoredDefaultsAsync() =>
        WithContextAsync(db => db.AppSettingDefaults.AsNoTracking().OrderBy(s => s.Key).ToListAsync());

    private Task ArrangeSettingAsync(string key, string value, string updatedAt = "2026-01-02T03:04:05.0000000Z") =>
        ArrangeAsync(db => db.AppSettings.Add(new AppSettingEntity { Key = key, Value = value, UpdatedAt = updatedAt }));

    private Task ArrangeDefaultAsync(string key, string value, string updatedAt = "2026-01-02T03:04:05.0000000Z") =>
        ArrangeAsync(db => db.AppSettingDefaults.Add(new AppSettingDefaultEntity { Key = key, Value = value, UpdatedAt = updatedAt }));

    // ── Guards ────────────────────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullContext_Throws()
    {
        var act = () => new EfAppSettingsRepository(null!, Clock());

        act.Should().Throw<ArgumentNullException>().WithParameterName("dbContext");
    }

    [Fact]
    public async Task Constructor_NullClock_Throws()
    {
        await using var db = CreateContext();

        var act = () => new EfAppSettingsRepository(db, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("clock");
    }

    [Fact]
    public async Task Repository_ImplementsThePort()
    {
        await using var db = CreateContext();

        CreateRepository(db).Should().BeAssignableTo<IAppSettingsRepository>();
    }

    // ── GetAsync ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAsync_MissingKey_ReturnsNull()
    {
        await using var db = CreateContext();

        var result = await CreateRepository(db).GetAsync(Key("NOT_THERE"));

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAsync_ExistingKey_MapsValueAndRoundTripTimestamp()
    {
        await ArrangeSettingAsync("GEMINI_MODEL", "gemini-x", "2026-03-04T05:06:07.0000000+02:00");
        await using var db = CreateContext();

        var result = await CreateRepository(db).GetAsync(GeminiModel);

        result.Should().NotBeNull();
        result!.Key.Value.Should().Be("GEMINI_MODEL");
        result.Value.Should().Be("gemini-x");
        result.UpdatedAt.Should().Be(new DateTimeOffset(2026, 3, 4, 3, 6, 7, TimeSpan.Zero));
        result.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_IsCaseInsensitive_AndKeepsTheStoredSpelling()
    {
        await ArrangeSettingAsync("Gemini_Model", "mixed");
        await using var db = CreateContext();

        var result = await CreateRepository(db).GetAsync(Key("gemini_MODEL"));

        result!.Key.Value.Should().Be("Gemini_Model");
        result.Value.Should().Be("mixed");
    }

    [Fact]
    public async Task GetAsync_DoesNotTrackTheEntity()
    {
        await ArrangeSettingAsync("GEMINI_MODEL", "gemini-x");
        await using var db = CreateContext();

        await CreateRepository(db).GetAsync(GeminiModel);

        db.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_SqliteDatetimeNowFormat_IsParsedAsUtc()
    {
        // The Phase 21 migration writes ACTIVE_PROMPT_SET_NAME with SQLite datetime('now').
        await ArrangeSettingAsync("LEGACY_NO_OFFSET", "v", "2026-05-08 12:00:00");
        await using var db = CreateContext();

        var result = await CreateRepository(db).GetAsync(Key("LEGACY_NO_OFFSET"));

        result!.UpdatedAt.Should().Be(new DateTimeOffset(2026, 5, 8, 12, 0, 0, TimeSpan.Zero));
        result.UpdatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    [Theory]
    [InlineData("not-a-date")]
    [InlineData("")]
    public async Task GetAsync_UnparsableLegacyTimestamp_FallsBackToUnixEpoch(string updatedAt)
    {
        await ArrangeSettingAsync("LEGACY_GARBAGE", "v", updatedAt);
        await using var db = CreateContext();

        var result = await CreateRepository(db).GetAsync(Key("LEGACY_GARBAGE"));

        result!.UpdatedAt.Should().Be(DateTimeOffset.UnixEpoch);
        result.Value.Should().Be("v");
    }

    [Fact]
    public async Task GetAsync_EmptyStoredValue_IsReturnedVerbatim()
    {
        await ArrangeSettingAsync("EMPTY_VALUE", "");
        await using var db = CreateContext();

        var result = await CreateRepository(db).GetAsync(Key("EMPTY_VALUE"));

        result!.Value.Should().BeEmpty();
    }

    // ── GetAllAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ReturnsEveryRowOrderedByKey_IncludingMigrationSeededPointer_WithoutTracking()
    {
        await ArrangeSettingAsync("ZEBRA", "z");
        await ArrangeSettingAsync("GEMINI_API_KEY", "secret", "garbage");
        await ArrangeSettingAsync("ALPHA", "a");
        await using var db = CreateContext();

        var result = await CreateRepository(db).GetAllAsync();

        result.Select(s => s.Key.Value).Should().Equal("ACTIVE_PROMPT_SET_NAME", "ALPHA", "GEMINI_API_KEY", "ZEBRA");
        result.Single(s => s.Key.Value == "ACTIVE_PROMPT_SET_NAME").Value.Should().Be("Default");
        result.Single(s => s.Key.Value == "GEMINI_API_KEY").Value.Should().Be("secret");
        result.Single(s => s.Key.Value == "GEMINI_API_KEY").UpdatedAt.Should().Be(DateTimeOffset.UnixEpoch);
        result.Single(s => s.Key.Value == "ALPHA").UpdatedAt
            .Should().Be(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        db.ChangeTracker.Entries().Should().BeEmpty();
    }

    // ── UpsertAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpsertAsync_NewKey_IsOnlyPersistedWhenTheUnitOfWorkCommits()
    {
        var updatedAt = new DateTimeOffset(2026, 7, 8, 11, 12, 13, TimeSpan.FromHours(2));
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.UpsertAsync(AppSetting.Create(GeminiModel, "gemini-new", updatedAt));

        (await StoredSettingsAsync()).Should().NotContain(s => s.Key == "GEMINI_MODEL", "the repository must not save");

        await new UnitOfWork(db).SaveChangesAsync();

        var row = (await StoredSettingsAsync()).Single(s => s.Key == "GEMINI_MODEL");
        row.Value.Should().Be("gemini-new");
        row.UpdatedAt.Should().Be("2026-07-08T09:12:13.0000000Z");
    }

    [Fact]
    public async Task UpsertAsync_ExistingKeyWithDifferentCasing_UpdatesTheStoredRow()
    {
        await ArrangeSettingAsync("GEMINI_MODEL", "old");
        await using var db = CreateContext();

        await CreateRepository(db).UpsertAsync(AppSetting.Create(Key("gemini_model"), "new", Now));
        await new UnitOfWork(db).SaveChangesAsync();

        var rows = (await StoredSettingsAsync()).Where(s => s.Key.Equals("GEMINI_MODEL", StringComparison.OrdinalIgnoreCase)).ToList();
        rows.Should().ContainSingle();
        rows[0].Key.Should().Be("GEMINI_MODEL");
        rows[0].Value.Should().Be("new");
        rows[0].UpdatedAt.Should().Be(NowText);
    }

    [Fact]
    public async Task UpsertAsync_SameNewKeyTwiceWithDifferentCasing_InOneUnitOfWork_WritesOneRowWithTheLastValue()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.UpsertAsync(AppSetting.Create(Key("OLLAMA_BASE_URL"), "first", Now));
        await repository.UpsertAsync(AppSetting.Create(Key("ollama_base_url"), "second", Now.AddMinutes(1)));
        await new UnitOfWork(db).SaveChangesAsync();

        var rows = (await StoredSettingsAsync()).Where(s => s.Key.Equals("OLLAMA_BASE_URL", StringComparison.OrdinalIgnoreCase)).ToList();
        rows.Should().ContainSingle();
        rows[0].Key.Should().Be("OLLAMA_BASE_URL");
        rows[0].Value.Should().Be("second");
        rows[0].UpdatedAt.Should().Be("2026-12-01T10:31:00.0000000Z");
    }

    [Fact]
    public async Task UpsertAsync_SameExistingKeyTwice_InOneUnitOfWork_UpdatesOnce()
    {
        await ArrangeSettingAsync("OLLAMA_BASE_URL", "old");
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.UpsertAsync(AppSetting.Create(OllamaBaseUrl, "first", Now));
        await repository.UpsertAsync(AppSetting.Create(Key("Ollama_Base_Url"), "second", Now));
        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredSettingsAsync()).Should().ContainSingle(s => s.Key == "OLLAMA_BASE_URL")
            .Which.Value.Should().Be("second");
    }

    [Fact]
    public async Task UpsertAsync_AfterGetAsync_InTheSameContext_DoesNotCollide()
    {
        // Mirrors UpdateSettingsCommandHandler: GetAsync (no tracking) then UpsertAsync.
        await ArrangeSettingAsync("GEMINI_MODEL", "old");
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        var setting = (await repository.GetAsync(GeminiModel))!;
        setting.UpdateValue("new", Now);
        await repository.UpsertAsync(setting);
        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredSettingsAsync()).Single(s => s.Key == "GEMINI_MODEL").Value.Should().Be("new");
    }

    [Fact]
    public async Task UpsertAsync_NullSetting_Throws()
    {
        await using var db = CreateContext();

        var act = () => CreateRepository(db).UpsertAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("setting");
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ExistingKeyWithDifferentCasing_IsRemovedWhenTheUnitOfWorkCommits()
    {
        await ArrangeSettingAsync("GEMINI_MODEL", "old");
        await using var db = CreateContext();

        await CreateRepository(db).DeleteAsync(Key("gemini_model"));

        (await StoredSettingsAsync()).Should().Contain(s => s.Key == "GEMINI_MODEL", "the repository must not save");

        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredSettingsAsync()).Should().NotContain(s => s.Key == "GEMINI_MODEL");
    }

    [Fact]
    public async Task DeleteAsync_MissingKey_IsANoOp()
    {
        await using var db = CreateContext();

        await CreateRepository(db).DeleteAsync(Key("NOT_THERE"));
        var affected = await new UnitOfWork(db).SaveChangesAsync();

        affected.Should().Be(0);
        (await StoredSettingsAsync()).Select(s => s.Key).Should().Equal("ACTIVE_PROMPT_SET_NAME");
    }

    [Fact]
    public async Task DeleteAsync_SameKeyTwice_InOneUnitOfWork_DoesNotCollide()
    {
        await ArrangeSettingAsync("GEMINI_MODEL", "old");
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.DeleteAsync(GeminiModel);
        await repository.DeleteAsync(Key("gemini_model"));
        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredSettingsAsync()).Should().NotContain(s => s.Key == "GEMINI_MODEL");
    }

    [Fact]
    public async Task DeleteThenUpsert_SameStoredKey_InOneUnitOfWork_KeepsTheRowWithTheNewValue()
    {
        await ArrangeSettingAsync("GEMINI_MODEL", "old");
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.DeleteAsync(GeminiModel);
        await repository.UpsertAsync(AppSetting.Create(Key("gemini_model"), "revived", Now));
        await new UnitOfWork(db).SaveChangesAsync();

        var row = (await StoredSettingsAsync()).Should().ContainSingle(s => s.Key == "GEMINI_MODEL").Which;
        row.Value.Should().Be("revived");
        row.UpdatedAt.Should().Be(NowText);
    }

    [Fact]
    public async Task UpsertThenDelete_NewKey_InOneUnitOfWork_WritesNothing()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.UpsertAsync(AppSetting.Create(GeminiModel, "transient", Now));
        await repository.DeleteAsync(Key("gemini_model"));
        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredSettingsAsync()).Should().NotContain(s => s.Key == "GEMINI_MODEL");
    }

    [Fact]
    public async Task DeleteAsync_NullKey_Throws()
    {
        await using var db = CreateContext();

        var act = () => CreateRepository(db).DeleteAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("key");
    }

    // ── SeedDefaultsAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task SeedDefaultsAsync_InsertsMissingKeys_AndPreservesExistingRowsCaseInsensitively()
    {
        await ArrangeSettingAsync("gemini_model", "user-choice", "2026-01-02T03:04:05.0000000Z");
        await using var db = CreateContext();

        await CreateRepository(db).SeedDefaultsAsync(new Dictionary<SettingKey, string>
        {
            [GeminiModel] = "gemini-2.5-pro",
            [OllamaBaseUrl] = "http://localhost:11434",
        });

        (await StoredSettingsAsync()).Should().NotContain(s => s.Key == "OLLAMA_BASE_URL", "the repository must not save");

        await new UnitOfWork(db).SaveChangesAsync();

        var rows = await StoredSettingsAsync();
        var existing = rows.Should().ContainSingle(s => s.Key.Equals("GEMINI_MODEL", StringComparison.OrdinalIgnoreCase)).Which;
        existing.Key.Should().Be("gemini_model");
        existing.Value.Should().Be("user-choice");
        existing.UpdatedAt.Should().Be("2026-01-02T03:04:05.0000000Z");

        var seeded = rows.Should().ContainSingle(s => s.Key == "OLLAMA_BASE_URL").Which;
        seeded.Value.Should().Be("http://localhost:11434");
        seeded.UpdatedAt.Should().Be(NowText);
    }

    [Fact]
    public async Task SeedDefaultsAsync_PreservesAnExistingBlankValue()
    {
        await ArrangeSettingAsync("GEMINI_MODEL", "");
        await using var db = CreateContext();

        await CreateRepository(db).SeedDefaultsAsync(new Dictionary<SettingKey, string> { [GeminiModel] = "gemini-2.5-pro" });
        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredSettingsAsync()).Single(s => s.Key == "GEMINI_MODEL").Value.Should().BeEmpty();
    }

    [Fact]
    public async Task SeedDefaultsAsync_CalledTwiceInOneUnitOfWork_FirstSeedWins()
    {
        // Mirrors SeedApplicationSettingsCommandHandler: defaults first, then environment overrides.
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.SeedDefaultsAsync(new Dictionary<SettingKey, string> { [Key("CLEMENTINE_DB_PATH")] = "first" });
        await repository.SeedDefaultsAsync(new Dictionary<SettingKey, string> { [Key("clementine_db_path")] = "second" });
        await new UnitOfWork(db).SaveChangesAsync();

        var row = (await StoredSettingsAsync()).Should().ContainSingle(s => s.Key.Equals("CLEMENTINE_DB_PATH", StringComparison.OrdinalIgnoreCase)).Which;
        row.Key.Should().Be("CLEMENTINE_DB_PATH");
        row.Value.Should().Be("first");
    }

    [Fact]
    public async Task SeedDefaultsAsync_AfterUpsertInTheSameUnitOfWork_KeepsTheUpsertedValue()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.UpsertAsync(AppSetting.Create(GeminiModel, "user", Now));
        await repository.SeedDefaultsAsync(new Dictionary<SettingKey, string> { [Key("gemini_model")] = "default" });
        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredSettingsAsync()).Should().ContainSingle(s => s.Key == "GEMINI_MODEL").Which.Value.Should().Be("user");
    }

    [Fact]
    public async Task SeedDefaultsAsync_AfterDeleteInTheSameUnitOfWork_TreatsTheKeyAsMissing()
    {
        await ArrangeSettingAsync("GEMINI_MODEL", "user");
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.DeleteAsync(GeminiModel);
        await repository.SeedDefaultsAsync(new Dictionary<SettingKey, string> { [GeminiModel] = "default" });
        await new UnitOfWork(db).SaveChangesAsync();

        var row = (await StoredSettingsAsync()).Should().ContainSingle(s => s.Key == "GEMINI_MODEL").Which;
        row.Value.Should().Be("default");
        row.UpdatedAt.Should().Be(NowText);
    }

    [Fact]
    public async Task SeedDefaultsAsync_DoesNotTouchAppSettingDefaults()
    {
        await using var db = CreateContext();

        await CreateRepository(db).SeedDefaultsAsync(new Dictionary<SettingKey, string> { [GeminiModel] = "gemini-2.5-pro" });
        await new UnitOfWork(db).SaveChangesAsync();

        (await StoredDefaultsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task SeedDefaultsAsync_NullDefaults_Throws()
    {
        await using var db = CreateContext();

        var act = () => CreateRepository(db).SeedDefaultsAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("defaults");
    }

    // ── WriteDefaultsAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task WriteDefaultsAsync_InsertsAndOverwritesDefaults_CaseInsensitively_WithoutTouchingAppSettings()
    {
        await ArrangeDefaultAsync("gemini_model", "gemini-old");
        var settingsBefore = await StoredSettingsAsync();
        await using var db = CreateContext();

        await CreateRepository(db).WriteDefaultsAsync(new Dictionary<SettingKey, string>
        {
            [GeminiModel] = "gemini-2.5-pro",
            [OllamaBaseUrl] = "http://localhost:11434",
        });

        (await StoredDefaultsAsync()).Single().Value.Should().Be("gemini-old", "the repository must not save");

        await new UnitOfWork(db).SaveChangesAsync();

        var defaults = await StoredDefaultsAsync();
        defaults.Should().HaveCount(2);
        var updated = defaults.Single(d => d.Key == "gemini_model");
        updated.Value.Should().Be("gemini-2.5-pro");
        updated.UpdatedAt.Should().Be(NowText);
        var inserted = defaults.Single(d => d.Key == "OLLAMA_BASE_URL");
        inserted.Value.Should().Be("http://localhost:11434");
        inserted.UpdatedAt.Should().Be(NowText);

        (await StoredSettingsAsync()).Should().BeEquivalentTo(settingsBefore);
    }

    [Fact]
    public async Task WriteDefaultsAsync_CalledTwiceInOneUnitOfWork_LastWriteWins()
    {
        await using var db = CreateContext();
        var repository = CreateRepository(db);

        await repository.WriteDefaultsAsync(new Dictionary<SettingKey, string> { [GeminiModel] = "first" });
        await repository.WriteDefaultsAsync(new Dictionary<SettingKey, string> { [Key("gemini_model")] = "second" });
        await new UnitOfWork(db).SaveChangesAsync();

        var row = (await StoredDefaultsAsync()).Should().ContainSingle().Which;
        row.Key.Should().Be("GEMINI_MODEL");
        row.Value.Should().Be("second");
    }

    [Fact]
    public async Task WriteDefaultsAsync_NullDefaults_Throws()
    {
        await using var db = CreateContext();

        var act = () => CreateRepository(db).WriteDefaultsAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("defaults");
    }

    // ── GetDefaultsAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task GetDefaultsAsync_EmptyTable_ReturnsEmptyDictionary()
    {
        await using var db = CreateContext();

        var result = await CreateRepository(db).GetDefaultsAsync();

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetDefaultsAsync_ReturnsEveryDefault_KeyedCaseInsensitively_WithoutTracking()
    {
        await ArrangeDefaultAsync("GEMINI_MODEL", "gemini-2.5-pro");
        await ArrangeDefaultAsync("OLLAMA_BASE_URL", "http://localhost:11434");
        await ArrangeSettingAsync("NOT_A_DEFAULT", "x");
        await using var db = CreateContext();

        var result = await CreateRepository(db).GetDefaultsAsync();

        result.Should().HaveCount(2);
        result[Key("gemini_model")].Should().Be("gemini-2.5-pro");
        result[OllamaBaseUrl].Should().Be("http://localhost:11434");
        result.Keys.Select(k => k.Value).Should().BeEquivalentTo("GEMINI_MODEL", "OLLAMA_BASE_URL");
        db.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task WriteThenGetDefaults_RoundTrips()
    {
        await using (var db = CreateContext())
        {
            await CreateRepository(db).WriteDefaultsAsync(new Dictionary<SettingKey, string> { [GeminiModel] = "gemini-2.5-pro" });
            await new UnitOfWork(db).SaveChangesAsync();
        }

        await using var verify = CreateContext();
        var result = await CreateRepository(verify).GetDefaultsAsync();

        result.Should().ContainSingle().Which.Value.Should().Be("gemini-2.5-pro");
    }

    // ── Cancellation ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAsync_CancelledToken_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await using var db = CreateContext();

        var act = () => CreateRepository(db).GetAsync(GeminiModel, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
