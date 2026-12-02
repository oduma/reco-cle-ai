using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Reco.Infrastructure.Persistence;

namespace Reco.Infrastructure.Tests.Persistence;

/// <summary>
/// Integration tests proving the EF Core migrations and <see cref="DatabaseBaseline"/> work on
/// EF Core 10 across the three startup states: fresh DB, pre-EF legacy DB, already-migrated DB.
/// Each test uses its own temp SQLite file; committed .db files are never touched.
/// </summary>
public sealed class DatabaseMigrationTests : IAsyncLifetime
{
    private static readonly string[] AllMigrationIds =
    [
        "20260506182629_InitialSchema",
        "20260506182637_CleanupRenamedPromptKeys",
        "20260508110734_Phase17_RecommendationHistory",
        "20260508120000_Phase19_AppSettingDefaults",
        "20260603000001_Phase21_PromptSets",
        "20260603000002_Phase21_ResolveSessionMemoryToken",
        "20260603000003_Phase22_ExtractResponseFormatAppendix",
        "20261201234834_AddSessionEventChatMode",
        CleanupLastFmMigrationId,
    ];

    private const string CleanupLastFmMigrationId = "20261202200054_CleanupLastFmSettings";

    private const string LastPreChatModeMigrationId = "20260603000003_Phase22_ExtractResponseFormatAppendix";
    private const string ChatModeMigrationId = "20261201234834_AddSessionEventChatMode";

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
        Path.Combine(Path.GetTempPath(), $"reco-migration-test-{Guid.NewGuid():N}.db");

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

    // ── Fresh DB ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task FreshDb_StampIfNeeded_IsNoOp()
    {
        await using var db = CreateContext();

        await DatabaseBaseline.StampIfNeededAsync(db);

        (await TableExistsAsync("__EFMigrationsHistory")).Should().BeFalse();
        (await TableExistsAsync("session_events")).Should().BeFalse();
    }

    [Fact]
    public async Task FreshDb_Migrate_AppliesAllNineMigrationsAndCreatesAllTables()
    {
        await using var db = CreateContext();

        await DatabaseBaseline.StampIfNeededAsync(db);
        await db.Database.MigrateAsync();

        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
        applied.Should().Equal(AllMigrationIds);
        applied.Should().BeInAscendingOrder(StringComparer.Ordinal);

        foreach (var table in AllTables)
        {
            (await TableExistsAsync(table)).Should().BeTrue($"table '{table}' should exist after migration");
        }

        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
        (await ColumnExistsAsync("session_events", "chat_mode")).Should().BeTrue();
        applied.Should().HaveCount(9);
        applied[^1].Should().Be(CleanupLastFmMigrationId);
        (await ScalarAsync("SELECT COUNT(*) FROM app_settings WHERE upper(key) LIKE 'LASTFM%';")).Should().Be(0L);
        (await ScalarAsync("SELECT COUNT(*) FROM app_setting_defaults WHERE upper(key) LIKE 'LASTFM%';")).Should().Be(0L);
    }

    // ── Pre-EF legacy DB ──────────────────────────────────────────────────────

    [Fact]
    public async Task LegacyDb_StampIfNeeded_StampsOnlyInitialSchemaWithEf10Version()
    {
        await CreateLegacySchemaWithSampleRowsAsync();
        await using var db = CreateContext();

        await DatabaseBaseline.StampIfNeededAsync(db);

        (await TableExistsAsync("__EFMigrationsHistory")).Should().BeTrue();
        var history = await ReadHistoryAsync();
        history.Should().ContainSingle();
        history[0].MigrationId.Should().Be("20260506182629_InitialSchema");
        history[0].ProductVersion.Should().StartWith("10.");
        history[0].ProductVersion.Should().Be(typeof(DbContext).Assembly.GetName().Version!.ToString());
    }

    [Fact]
    public async Task LegacyDb_StampThenMigrate_AppliesRemainingEightAndPreservesData()
    {
        await CreateLegacySchemaWithSampleRowsAsync();
        await using var db = CreateContext();

        await DatabaseBaseline.StampIfNeededAsync(db);
        (await db.Database.GetPendingMigrationsAsync()).Should().Equal(AllMigrationIds.Skip(1));

        await db.Database.MigrateAsync();

        (await db.Database.GetAppliedMigrationsAsync()).Should().Equal(AllMigrationIds).And.HaveCount(9);
        foreach (var table in AllTables)
        {
            (await TableExistsAsync(table)).Should().BeTrue($"table '{table}' should exist after migration");
        }

        // Seeded rows survive.
        (await ScalarAsync("SELECT value FROM app_settings WHERE key = 'GEMINI_MODEL';"))
            .Should().Be("gemini-legacy");
        (await ScalarAsync("SELECT content FROM diary_entries WHERE date = '2026-05-01';"))
            .Should().Be("Legacy diary entry");
        (await ScalarAsync("SELECT value FROM session_state WHERE key = 'some_flag';"))
            .Should().Be("on");
        (await ScalarAsync("SELECT content FROM session_events WHERE id = 1;"))
            .Should().Be("play something moody");

        // Expected transformations by later migrations.
        (await ScalarAsync("SELECT prompt_set_name FROM session_events WHERE id = 1;"))
            .Should().Be("Default");
        (await ScalarAsync("SELECT value FROM session_state WHERE key = 'active_reply_id:Default';"))
            .Should().Be("42");
        (await ScalarAsync("SELECT COUNT(*) FROM session_state WHERE key = 'active_reply_id';"))
            .Should().Be(0L);
        (await ScalarAsync("SELECT COUNT(*) FROM app_settings WHERE key = 'CHAT_SYSTEM_INSTRUCTION';"))
            .Should().Be(0L);
        (await ScalarAsync("SELECT COUNT(*) FROM prompt_sets WHERE name = 'Default';"))
            .Should().Be(1L);

        // Epic #65: the pre-existing row gains chat_mode = NULL and still reads back through EF.
        (await ScalarAsync("SELECT chat_mode FROM session_events WHERE id = 1;")).Should().Be(DBNull.Value);
        var legacyEvent = await db.SessionEvents.AsNoTracking().SingleAsync(e => e.Id == 1);
        legacyEvent.ChatMode.Should().BeNull();
        legacyEvent.Content.Should().Be("play something moody");
        legacyEvent.Mood.Should().Be("Noir");

        // Epic #83: legacy Last.fm settings are removed by CleanupLastFmSettings.
        (await ScalarAsync("SELECT COUNT(*) FROM app_settings WHERE key COLLATE NOCASE LIKE 'LASTFM%';"))
            .Should().Be(0L);
    }

    // ── Already-migrated DB ───────────────────────────────────────────────────

    [Fact]
    public async Task MigratedDb_StampIfNeededAgain_ChangesNothing()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
        var before = await ReadHistoryAsync();

        await DatabaseBaseline.StampIfNeededAsync(db);

        var after = await ReadHistoryAsync();
        after.Should().HaveCount(AllMigrationIds.Length);
        after.Should().Equal(before);
        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();

        await db.Database.MigrateAsync();
        (await ReadHistoryAsync()).Should().Equal(before);
    }

    // ── Seven-migration DB (before Epic #65) ──────────────────────────────────

    [Fact]
    public async Task SevenMigrationDb_Migrate_AppliesOnlyTheChatModeMigration_AndExistingRowsGetNullChatMode()
    {
        await using (var seven = CreateContext())
        {
            await seven.GetService<IMigrator>().MigrateAsync(LastPreChatModeMigrationId);
        }

        (await ColumnExistsAsync("session_events", "chat_mode")).Should().BeFalse();
        await ExecuteAsync("""
            INSERT INTO session_events (event_type, timestamp, content, prompt_set_name) VALUES
                ('user-chat', '2026-11-30T10:00:00.0000000Z', 'old prompt', 'Default'),
                ('ai-reply',  '2026-11-30T10:00:05.0000000Z', 'old reply',  'Default');
            """);

        await using var db = CreateContext();
        await DatabaseBaseline.StampIfNeededAsync(db);
        (await db.Database.GetPendingMigrationsAsync()).Should().Equal(ChatModeMigrationId, CleanupLastFmMigrationId);

        await db.Database.MigrateAsync();

        (await db.Database.GetAppliedMigrationsAsync()).Should().Equal(AllMigrationIds);
        (await ScalarAsync("SELECT COUNT(*) FROM session_events WHERE chat_mode IS NULL;")).Should().Be(2L);
        var rows = await db.SessionEvents.AsNoTracking().OrderBy(e => e.Id).ToListAsync();
        rows.Select(r => r.Content).Should().Equal("old prompt", "old reply");
        rows.Should().OnlyContain(r => r.ChatMode == null);
    }

    [Fact]
    public async Task ChatModeMigration_Down_DropsTheColumnAndKeepsRows()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
        await ExecuteAsync("""
            INSERT INTO session_events (event_type, timestamp, content, chat_mode)
                VALUES ('ai-reply', '2026-12-01T10:00:00.0000000Z', 'reply', 'discuss');
            """);

        await db.GetService<IMigrator>().MigrateAsync(LastPreChatModeMigrationId);

        (await ColumnExistsAsync("session_events", "chat_mode")).Should().BeFalse();
        (await ScalarAsync("SELECT content FROM session_events;")).Should().Be("reply");
    }

    // ── Eight-migration DB (before Epic #83) ──────────────────────────────────

    [Fact]
    public async Task EightMigrationDb_Migrate_RemovesLastFmRowsCaseInsensitively_AndKeepsUnrelatedRows()
    {
        await using (var eight = CreateContext())
        {
            await eight.GetService<IMigrator>().MigrateAsync(ChatModeMigrationId);
        }

        await ExecuteAsync("""
            INSERT INTO app_settings (key, value, updated_at) VALUES
                ('LASTFM_API_KEY',  'secret-key',   '2026-12-01T10:00:00Z'),
                ('LASTFM_BASE_URL', 'https://lfm/', '2026-12-01T10:00:00Z'),
                ('LastFm_Api_Key',  'mixed-key',    '2026-12-01T10:00:00Z'),
                ('lastfm_base_url', 'mixed-url',    '2026-12-01T10:00:00Z'),
                ('GEMINI_MODEL',    'gemini-x',     '2026-12-01T10:00:00Z'),
                ('LASTFM_API_KEY_BACKUP', 'keep',   '2026-12-01T10:00:00Z');
            INSERT INTO app_setting_defaults (key, value, updated_at) VALUES
                ('LASTFM_API_KEY',  'secret-key',   '2026-12-01T10:00:00Z'),
                ('LASTFM_BASE_URL', 'https://lfm/', '2026-12-01T10:00:00Z'),
                ('LastFm_Api_Key',  'mixed-key',    '2026-12-01T10:00:00Z'),
                ('lastfm_base_url', 'mixed-url',    '2026-12-01T10:00:00Z'),
                ('GEMINI_MODEL',    'gemini-x',     '2026-12-01T10:00:00Z');
            """);

        const string unrelatedSettingsSql = "SELECT COUNT(*) FROM app_settings WHERE upper(key) NOT IN ('LASTFM_API_KEY', 'LASTFM_BASE_URL');";
        const string unrelatedDefaultsSql = "SELECT COUNT(*) FROM app_setting_defaults WHERE upper(key) NOT IN ('LASTFM_API_KEY', 'LASTFM_BASE_URL');";
        var unrelatedSettingsBefore = await ScalarAsync(unrelatedSettingsSql);
        var unrelatedDefaultsBefore = await ScalarAsync(unrelatedDefaultsSql);

        await using var db = CreateContext();
        await DatabaseBaseline.StampIfNeededAsync(db);
        (await db.Database.GetPendingMigrationsAsync()).Should().Equal(CleanupLastFmMigrationId);

        await db.Database.MigrateAsync();

        (await db.Database.GetAppliedMigrationsAsync()).Should().Equal(AllMigrationIds);
        foreach (var table in new[] { "app_settings", "app_setting_defaults" })
        {
            (await ScalarAsync($"SELECT COUNT(*) FROM {table} WHERE upper(key) IN ('LASTFM_API_KEY', 'LASTFM_BASE_URL');"))
                .Should().Be(0L, $"Last.fm rows should be removed from '{table}'");
            (await ScalarAsync($"SELECT value FROM {table} WHERE key = 'GEMINI_MODEL';"))
                .Should().Be("gemini-x", $"unrelated rows in '{table}' should be intact");
        }
        (await ScalarAsync("SELECT value FROM app_settings WHERE key = 'LASTFM_API_KEY_BACKUP';")).Should().Be("keep");
        (await ScalarAsync(unrelatedSettingsSql)).Should().Be(unrelatedSettingsBefore);
        (await ScalarAsync(unrelatedDefaultsSql)).Should().Be(unrelatedDefaultsBefore);
        (await ScalarAsync("SELECT COUNT(*) FROM app_settings;")).Should().Be(unrelatedSettingsBefore);
        (await ScalarAsync("SELECT COUNT(*) FROM app_setting_defaults;")).Should().Be(unrelatedDefaultsBefore);
    }

    [Fact]
    public async Task CleanupLastFmMigration_Down_IsNoOpAndSucceeds()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
        await ExecuteAsync("""
            INSERT INTO app_settings (key, value, updated_at)
                VALUES ('GEMINI_MODEL', 'gemini-x', '2026-12-01T10:00:00Z');
            """);

        await db.GetService<IMigrator>().MigrateAsync(ChatModeMigrationId);

        (await db.Database.GetAppliedMigrationsAsync()).Should().Equal(AllMigrationIds.SkipLast(1));
        (await db.Database.GetPendingMigrationsAsync()).Should().Equal(CleanupLastFmMigrationId);
        (await ColumnExistsAsync("session_events", "chat_mode")).Should().BeTrue();
        (await ScalarAsync("SELECT value FROM app_settings WHERE key = 'GEMINI_MODEL';")).Should().Be("gemini-x");
        (await ScalarAsync("SELECT COUNT(*) FROM app_settings WHERE upper(key) LIKE 'LASTFM%';")).Should().Be(0L);
    }

    // ── Model / snapshot alignment ────────────────────────────────────────────

    [Fact]
    public void Model_HasNoPendingModelChanges()
    {
        using var db = CreateContext();

        db.Database.HasPendingModelChanges().Should().BeFalse();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Creates the pre-EF schema exactly as the InitialSchema migration defines it.</summary>
    private async Task CreateLegacySchemaWithSampleRowsAsync()
    {
        await ExecuteAsync("""
            CREATE TABLE app_settings (
                key        TEXT NOT NULL CONSTRAINT PK_app_settings PRIMARY KEY,
                value      TEXT NOT NULL,
                updated_at TEXT NOT NULL
            );
            CREATE TABLE diary_entries (
                date       TEXT NOT NULL CONSTRAINT PK_diary_entries PRIMARY KEY,
                content    TEXT NOT NULL,
                created_at TEXT NOT NULL
            );
            CREATE TABLE session_events (
                id                 INTEGER NOT NULL CONSTRAINT PK_session_events PRIMARY KEY AUTOINCREMENT,
                event_type         TEXT    NOT NULL,
                timestamp          TEXT    NOT NULL,
                user_label         TEXT    NOT NULL DEFAULT 'me',
                content            TEXT    NULL,
                artist             TEXT    NULL,
                album              TEXT    NULL,
                title              TEXT    NULL,
                duration_seconds   REAL    NULL,
                is_active          INTEGER NOT NULL DEFAULT 1,
                conversation_block INTEGER NULL,
                mood               TEXT    NULL
            );
            CREATE TABLE session_state (
                key   TEXT NOT NULL CONSTRAINT PK_session_state PRIMARY KEY,
                value TEXT NULL
            );
            CREATE INDEX idx_se_conversation_block ON session_events (conversation_block);
            CREATE INDEX idx_se_is_active ON session_events (is_active);

            INSERT INTO app_settings (key, value, updated_at) VALUES
                ('GEMINI_MODEL', 'gemini-legacy', '2026-05-01T10:00:00Z'),
                ('CHAT_SYSTEM_INSTRUCTION', 'dead key', '2026-05-01T10:00:00Z');
            INSERT INTO diary_entries (date, content, created_at) VALUES
                ('2026-05-01', 'Legacy diary entry', '2026-05-02T08:00:00Z');
            INSERT INTO session_events (event_type, timestamp, content, mood) VALUES
                ('user_prompt', '2026-05-01T10:00:00Z', 'play something moody', 'Noir');
            INSERT INTO session_state (key, value) VALUES
                ('some_flag', 'on'),
                ('active_reply_id', '42');
            """);
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var conn = new SqliteConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<object?> ScalarAsync(string sql)
    {
        await using var conn = new SqliteConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        return await cmd.ExecuteScalarAsync();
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

    private async Task<bool> ColumnExistsAsync(string table, string column)
    {
        await using var conn = new SqliteConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM pragma_table_info($table) WHERE name = $column;";
        cmd.Parameters.AddWithValue("$table", table);
        cmd.Parameters.AddWithValue("$column", column);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    private async Task<List<(string MigrationId, string ProductVersion)>> ReadHistoryAsync()
    {
        await using var conn = new SqliteConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory ORDER BY MigrationId;";
        await using var reader = await cmd.ExecuteReaderAsync();
        var rows = new List<(string, string)>();
        while (await reader.ReadAsync()) rows.Add((reader.GetString(0), reader.GetString(1)));
        return rows;
    }
}
