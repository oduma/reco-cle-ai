using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Tests.Persistence;

/// <summary>
/// Verifies the <see cref="AppDbContext"/> model produced by the extracted
/// <c>IEntityTypeConfiguration</c> classes (tables, columns, keys, indexes, defaults) and that
/// every DbSet round-trips against a freshly migrated temp SQLite database.
/// </summary>
public sealed class AppDbContextModelTests : IAsyncLifetime
{
    private static readonly string[] AllTables =
    [
        "app_settings",
        "app_setting_defaults",
        "diary_entries",
        "session_events",
        "session_state",
        "recommendation_history",
        "prompt_sets",
    ];

    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"reco-model-test-{Guid.NewGuid():N}.db");

    private string ConnectionString => $"Data Source={_dbPath};Pooling=False";

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { _dbPath, _dbPath + "-journal", _dbPath + "-wal", _dbPath + "-shm" })
        {
            if (File.Exists(path)) File.Delete(path);
        }
        return Task.CompletedTask;
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(ConnectionString).Options);

    private async Task<AppDbContext> CreateMigratedContextAsync()
    {
        var db = CreateContext();
        await db.Database.MigrateAsync();
        return db;
    }

    /// <summary>Design-time model keeps annotations (defaults, migration exclusion) the runtime model drops.</summary>
    private static IModel DesignTimeModel(AppDbContext db) => db.GetService<IDesignTimeModel>().Model;

    private static IEntityType Entity<T>(AppDbContext db) =>
        DesignTimeModel(db).FindEntityType(typeof(T)) ?? throw new InvalidOperationException(typeof(T).Name);

    private static Dictionary<string, string> PropertyToColumn(IEntityType entityType)
    {
        var table = StoreObjectIdentifier.Table(entityType.GetTableName()!, entityType.GetSchema());
        return entityType.GetProperties().ToDictionary(p => p.Name, p => p.GetColumnName(table)!);
    }

    // ── Model shape ───────────────────────────────────────────────────────────

    [Fact]
    public void Model_ContainsExactlyTheSevenEntityTypes()
    {
        using var db = CreateContext();

        DesignTimeModel(db).GetEntityTypes().Select(e => e.ClrType).Should().BeEquivalentTo(new[]
        {
            typeof(SessionEventEntity),
            typeof(AppSettingEntity),
            typeof(AppSettingDefaultEntity),
            typeof(SessionStateEntity),
            typeof(DiaryEntryEntity),
            typeof(RecommendationHistoryEntity),
            typeof(PromptSetEntity),
        });
        DesignTimeModel(db).GetEntityTypes().Select(e => e.GetTableName()).Should().BeEquivalentTo(AllTables);
    }

    [Fact]
    public void SessionEventEntity_MapsToSessionEventsTable()
    {
        using var db = CreateContext();
        var e = Entity<SessionEventEntity>(db);

        e.GetTableName().Should().Be("session_events");
        e.IsTableExcludedFromMigrations().Should().BeFalse();
        PropertyToColumn(e).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            [nameof(SessionEventEntity.Id)]                = "id",
            [nameof(SessionEventEntity.EventType)]         = "event_type",
            [nameof(SessionEventEntity.Timestamp)]         = "timestamp",
            [nameof(SessionEventEntity.UserLabel)]         = "user_label",
            [nameof(SessionEventEntity.Content)]           = "content",
            [nameof(SessionEventEntity.Artist)]            = "artist",
            [nameof(SessionEventEntity.Album)]             = "album",
            [nameof(SessionEventEntity.Title)]             = "title",
            [nameof(SessionEventEntity.DurationSeconds)]   = "duration_seconds",
            [nameof(SessionEventEntity.IsActive)]          = "is_active",
            [nameof(SessionEventEntity.ConversationBlock)] = "conversation_block",
            [nameof(SessionEventEntity.Mood)]              = "mood",
            [nameof(SessionEventEntity.PromptSetName)]     = "prompt_set_name",
            [nameof(SessionEventEntity.ChatMode)]          = "chat_mode",
        });
        e.FindPrimaryKey()!.Properties.Select(p => p.Name).Should().Equal(nameof(SessionEventEntity.Id));

        e.FindProperty(nameof(SessionEventEntity.EventType))!.IsNullable.Should().BeFalse();
        e.FindProperty(nameof(SessionEventEntity.Timestamp))!.IsNullable.Should().BeFalse();
        e.FindProperty(nameof(SessionEventEntity.Content))!.IsNullable.Should().BeTrue();
        e.FindProperty(nameof(SessionEventEntity.ChatMode))!.IsNullable.Should().BeTrue();
        e.FindProperty(nameof(SessionEventEntity.ChatMode))!.GetDefaultValue().Should().BeNull();

        e.FindProperty(nameof(SessionEventEntity.UserLabel))!.GetDefaultValue().Should().Be("me");
        e.FindProperty(nameof(SessionEventEntity.IsActive))!.GetDefaultValue().Should().Be(1);
        e.FindProperty(nameof(SessionEventEntity.PromptSetName))!.GetDefaultValue().Should().Be("Default");

        var indexes = e.GetIndexes().ToDictionary(i => i.GetDatabaseName()!);
        indexes.Keys.Should().BeEquivalentTo("idx_se_is_active", "idx_se_conversation_block");
        indexes["idx_se_is_active"].Properties.Select(p => p.Name).Should().Equal(nameof(SessionEventEntity.IsActive));
        indexes["idx_se_is_active"].IsUnique.Should().BeFalse();
        indexes["idx_se_conversation_block"].Properties.Select(p => p.Name)
            .Should().Equal(nameof(SessionEventEntity.ConversationBlock));
        indexes["idx_se_conversation_block"].IsUnique.Should().BeFalse();
    }

    [Fact]
    public void AppSettingEntity_MapsToAppSettingsTable()
    {
        using var db = CreateContext();
        var e = Entity<AppSettingEntity>(db);

        e.GetTableName().Should().Be("app_settings");
        e.IsTableExcludedFromMigrations().Should().BeFalse();
        PropertyToColumn(e).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            [nameof(AppSettingEntity.Key)]       = "key",
            [nameof(AppSettingEntity.Value)]     = "value",
            [nameof(AppSettingEntity.UpdatedAt)] = "updated_at",
        });
        e.FindPrimaryKey()!.Properties.Select(p => p.Name).Should().Equal(nameof(AppSettingEntity.Key));
        e.GetIndexes().Should().BeEmpty();
    }

    [Fact]
    public void AppSettingDefaultEntity_MapsToAppSettingDefaultsTable_ExcludedFromMigrations()
    {
        using var db = CreateContext();
        var e = Entity<AppSettingDefaultEntity>(db);

        e.GetTableName().Should().Be("app_setting_defaults");
        e.IsTableExcludedFromMigrations().Should().BeTrue();
        PropertyToColumn(e).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            [nameof(AppSettingDefaultEntity.Key)]       = "key",
            [nameof(AppSettingDefaultEntity.Value)]     = "value",
            [nameof(AppSettingDefaultEntity.UpdatedAt)] = "updated_at",
        });
        e.FindPrimaryKey()!.Properties.Select(p => p.Name).Should().Equal(nameof(AppSettingDefaultEntity.Key));
        e.GetIndexes().Should().BeEmpty();
    }

    [Fact]
    public void SessionStateEntity_MapsToSessionStateTable()
    {
        using var db = CreateContext();
        var e = Entity<SessionStateEntity>(db);

        e.GetTableName().Should().Be("session_state");
        e.IsTableExcludedFromMigrations().Should().BeFalse();
        PropertyToColumn(e).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            [nameof(SessionStateEntity.Key)]   = "key",
            [nameof(SessionStateEntity.Value)] = "value",
        });
        e.FindPrimaryKey()!.Properties.Select(p => p.Name).Should().Equal(nameof(SessionStateEntity.Key));
        e.FindProperty(nameof(SessionStateEntity.Value))!.IsNullable.Should().BeTrue();
        e.GetIndexes().Should().BeEmpty();
    }

    [Fact]
    public void DiaryEntryEntity_MapsToDiaryEntriesTable()
    {
        using var db = CreateContext();
        var e = Entity<DiaryEntryEntity>(db);

        e.GetTableName().Should().Be("diary_entries");
        e.IsTableExcludedFromMigrations().Should().BeFalse();
        PropertyToColumn(e).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            [nameof(DiaryEntryEntity.Date)]      = "date",
            [nameof(DiaryEntryEntity.Content)]   = "content",
            [nameof(DiaryEntryEntity.CreatedAt)] = "created_at",
        });
        e.FindPrimaryKey()!.Properties.Select(p => p.Name).Should().Equal(nameof(DiaryEntryEntity.Date));
        e.GetIndexes().Should().BeEmpty();
    }

    [Fact]
    public void RecommendationHistoryEntity_MapsToRecommendationHistoryTable()
    {
        using var db = CreateContext();
        var e = Entity<RecommendationHistoryEntity>(db);

        e.GetTableName().Should().Be("recommendation_history");
        e.IsTableExcludedFromMigrations().Should().BeFalse();
        PropertyToColumn(e).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            [nameof(RecommendationHistoryEntity.Id)]         = "id",
            [nameof(RecommendationHistoryEntity.Artist)]     = "artist",
            [nameof(RecommendationHistoryEntity.Title)]      = "title",
            [nameof(RecommendationHistoryEntity.Album)]      = "album",
            [nameof(RecommendationHistoryEntity.RecordedAt)] = "recorded_at",
        });
        e.FindPrimaryKey()!.Properties.Select(p => p.Name).Should().Equal(nameof(RecommendationHistoryEntity.Id));
        e.FindProperty(nameof(RecommendationHistoryEntity.Album))!.IsNullable.Should().BeTrue();

        var index = e.GetIndexes().Should().ContainSingle().Subject;
        index.GetDatabaseName().Should().Be("idx_rh_recorded_at");
        index.Properties.Select(p => p.Name).Should().Equal(nameof(RecommendationHistoryEntity.RecordedAt));
        index.IsUnique.Should().BeFalse();
    }

    [Fact]
    public void PromptSetEntity_MapsToPromptSetsTable()
    {
        using var db = CreateContext();
        var e = Entity<PromptSetEntity>(db);

        e.GetTableName().Should().Be("prompt_sets");
        e.IsTableExcludedFromMigrations().Should().BeFalse();
        PropertyToColumn(e).Should().BeEquivalentTo(new Dictionary<string, string>
        {
            [nameof(PromptSetEntity.Id)]                   = "id",
            [nameof(PromptSetEntity.Name)]                 = "name",
            [nameof(PromptSetEntity.UseSession)]           = "use_session",
            [nameof(PromptSetEntity.RecommendationPrompt)] = "recommendation_prompt",
            [nameof(PromptSetEntity.CreatedAt)]            = "created_at",
            [nameof(PromptSetEntity.UpdatedAt)]            = "updated_at",
        });
        e.FindPrimaryKey()!.Properties.Select(p => p.Name).Should().Equal(nameof(PromptSetEntity.Id));
        e.FindProperty(nameof(PromptSetEntity.UseSession))!.GetDefaultValue().Should().Be(1);

        var index = e.GetIndexes().Should().ContainSingle().Subject;
        index.GetDatabaseName().Should().Be("idx_ps_name");
        index.Properties.Select(p => p.Name).Should().Equal(nameof(PromptSetEntity.Name));
        index.IsUnique.Should().BeTrue();
    }

    // ── Migrated database ─────────────────────────────────────────────────────

    [Fact]
    public async Task Migrate_CreatesAllSevenTables()
    {
        await using var db = await CreateMigratedContextAsync();

        foreach (var table in AllTables)
        {
            (await TableExistsAsync(table)).Should().BeTrue($"table '{table}' should exist after migration");
        }
    }

    [Fact]
    public async Task Migrate_ColumnDefaultsAreAppliedByTheDatabase()
    {
        await using (await CreateMigratedContextAsync()) { }

        await ExecuteAsync("""
            INSERT INTO session_events (event_type, timestamp) VALUES ('user_prompt', '2026-12-01T10:00:00Z');
            INSERT INTO prompt_sets (name, recommendation_prompt, created_at, updated_at)
                VALUES ('Defaults Probe', 'prompt', '2026-12-01T10:00:00Z', '2026-12-01T10:00:00Z');
            """);

        await using var db = CreateContext();
        var ev = await db.SessionEvents.AsNoTracking().SingleAsync();
        ev.UserLabel.Should().Be("me");
        ev.IsActive.Should().Be(1);
        ev.PromptSetName.Should().Be("Default");

        var set = await db.PromptSets.AsNoTracking().SingleAsync(p => p.Name == "Defaults Probe");
        set.UseSession.Should().Be(1);
    }

    [Fact]
    public void Model_HasNoPendingModelChanges()
    {
        using var db = CreateContext();

        db.Database.HasPendingModelChanges().Should().BeFalse();
    }

    [Fact]
    public async Task Migrate_AddsSessionEventsChatModeAsNullableTextWithoutDefault()
    {
        await using (await CreateMigratedContextAsync()) { }

        await using var conn = new SqliteConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT type, \"notnull\", dflt_value FROM pragma_table_info('session_events') WHERE name = 'chat_mode';";
        await using var reader = await cmd.ExecuteReaderAsync();

        (await reader.ReadAsync()).Should().BeTrue("session_events.chat_mode should exist");
        reader.GetString(0).Should().Be("TEXT");
        reader.GetInt64(1).Should().Be(0L, "chat_mode is nullable");
        reader.IsDBNull(2).Should().BeTrue("chat_mode has no default");
        (await reader.ReadAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Migrate_SessionEventInsertedWithoutChatMode_ReadsBackNull()
    {
        await using (await CreateMigratedContextAsync()) { }
        await ExecuteAsync("INSERT INTO session_events (event_type, timestamp) VALUES ('ai-reply', '2026-12-01T10:00:00Z');");

        await using var db = CreateContext();
        (await db.SessionEvents.AsNoTracking().SingleAsync()).ChatMode.Should().BeNull();
    }

    // ── SaveChanges round-trips (one per DbSet) ───────────────────────────────

    [Fact]
    public async Task AppSettingDefaults_InsertAndReadBack_OnMigratedDb()
    {
        var row = new AppSettingDefaultEntity
        {
            Key = "TEST_DEFAULT_KEY", Value = "default-value", UpdatedAt = "2026-12-01T10:00:00Z",
        };

        await using (var db = await CreateMigratedContextAsync())
        {
            db.AppSettingDefaults.Add(row);
            await db.SaveChangesAsync();
        }

        await using var reader = CreateContext();
        var stored = await reader.AppSettingDefaults.AsNoTracking().SingleAsync(x => x.Key == "TEST_DEFAULT_KEY");
        stored.Should().BeEquivalentTo(row);
    }

    [Fact]
    public async Task AppSettings_RoundTrip()
    {
        var row = new AppSettingEntity { Key = "TEST_KEY", Value = "v", UpdatedAt = "2026-12-01T10:00:00Z" };

        await using (var db = await CreateMigratedContextAsync())
        {
            db.AppSettings.Add(row);
            await db.SaveChangesAsync();
        }

        await using var reader = CreateContext();
        var stored = await reader.AppSettings.AsNoTracking().SingleAsync(x => x.Key == "TEST_KEY");
        stored.Should().BeEquivalentTo(row);
    }

    [Fact]
    public async Task SessionEvents_RoundTrip()
    {
        var row = new SessionEventEntity
        {
            EventType         = "track_add",
            Timestamp         = "2026-12-01T10:00:00Z",
            UserLabel         = "someone",
            Content           = "content",
            Artist            = "Artist",
            Album             = "Album",
            Title             = "Title",
            DurationSeconds   = 215.5,
            IsActive          = 0,
            ConversationBlock = 7,
            Mood              = "Noir",
            PromptSetName     = "Custom",
            ChatMode          = "discuss",
        };

        await using (var db = await CreateMigratedContextAsync())
        {
            db.SessionEvents.Add(row);
            await db.SaveChangesAsync();
            row.Id.Should().BePositive();
        }

        await using var reader = CreateContext();
        var stored = await reader.SessionEvents.AsNoTracking().SingleAsync(x => x.Id == row.Id);
        stored.Should().BeEquivalentTo(row);
    }

    [Fact]
    public async Task SessionState_RoundTrip()
    {
        var row = new SessionStateEntity { Key = "active_reply_id:Default", Value = "42" };
        var nullValueRow = new SessionStateEntity { Key = "nullable", Value = null };

        await using (var db = await CreateMigratedContextAsync())
        {
            db.SessionState.AddRange(row, nullValueRow);
            await db.SaveChangesAsync();
        }

        await using var reader = CreateContext();
        (await reader.SessionState.AsNoTracking().SingleAsync(x => x.Key == row.Key)).Should().BeEquivalentTo(row);
        (await reader.SessionState.AsNoTracking().SingleAsync(x => x.Key == "nullable")).Value.Should().BeNull();
    }

    [Fact]
    public async Task DiaryEntries_RoundTrip()
    {
        var row = new DiaryEntryEntity { Date = "2026-11-30", Content = "Dear diary", CreatedAt = "2026-12-01T08:00:00Z" };

        await using (var db = await CreateMigratedContextAsync())
        {
            db.DiaryEntries.Add(row);
            await db.SaveChangesAsync();
        }

        await using var reader = CreateContext();
        var stored = await reader.DiaryEntries.AsNoTracking().SingleAsync(x => x.Date == "2026-11-30");
        stored.Should().BeEquivalentTo(row);
    }

    [Fact]
    public async Task RecommendationHistory_RoundTrip()
    {
        var row = new RecommendationHistoryEntity
        {
            Artist = "Artist", Title = "Title", Album = "Album", RecordedAt = "2026-12-01T10:00:00Z",
        };

        await using (var db = await CreateMigratedContextAsync())
        {
            db.RecommendationHistory.Add(row);
            await db.SaveChangesAsync();
            row.Id.Should().BePositive();
        }

        await using var reader = CreateContext();
        var stored = await reader.RecommendationHistory.AsNoTracking().SingleAsync(x => x.Id == row.Id);
        stored.Should().BeEquivalentTo(row);
    }

    [Fact]
    public async Task PromptSets_RoundTrip()
    {
        var row = new PromptSetEntity
        {
            Name                 = "Round Trip Set",
            UseSession           = 0,
            RecommendationPrompt = "Recommend {minTracks}-{maxTracks} tracks.",
            CreatedAt            = "2026-12-01T10:00:00Z",
            UpdatedAt            = "2026-12-01T11:00:00Z",
        };

        await using (var db = await CreateMigratedContextAsync())
        {
            db.PromptSets.Add(row);
            await db.SaveChangesAsync();
            row.Id.Should().BePositive();
        }

        await using var reader = CreateContext();
        var stored = await reader.PromptSets.AsNoTracking().SingleAsync(x => x.Id == row.Id);
        stored.Should().BeEquivalentTo(row);
    }

    [Fact]
    public async Task PromptSets_DuplicateName_ViolatesUniqueIndex()
    {
        await using var db = await CreateMigratedContextAsync();
        db.PromptSets.Add(new PromptSetEntity
        {
            Name = "Dup", RecommendationPrompt = "p", CreatedAt = "t", UpdatedAt = "t",
        });
        await db.SaveChangesAsync();

        db.PromptSets.Add(new PromptSetEntity
        {
            Name = "Dup", RecommendationPrompt = "p2", CreatedAt = "t", UpdatedAt = "t",
        });
        var act = () => db.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task ExecuteAsync(string sql)
    {
        await using var conn = new SqliteConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<bool> TableExistsAsync(string name)
    {
        await using var conn = new SqliteConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        cmd.Parameters.AddWithValue("$name", name);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }
}
