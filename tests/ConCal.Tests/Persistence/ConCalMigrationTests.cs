using ConCal.Tests.Persistence.TestSupport;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConCalMigrationTests : IDisposable
{
    private const string HistoryTable = "__EFMigrationsHistory";

    private const string EfInfrastructurePrefix = "__EF";

    private static readonly string[] AppTables =
        ["album_curator_cache", "credit_decomposition_cache", "processing_status", "song_artist_connections"];

    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    public sealed record ColumnInfo(string Name, string Type, bool NotNull, string? DefaultValue, int PrimaryKeyPosition);

    public sealed record IndexInfo(string Name, bool Unique, IReadOnlyList<string> Columns);

    public static TheoryData<string, ColumnInfo[]> ExpectedColumns => new()
    {
        {
            "processing_status",
            [
                new("filename", "TEXT", true, null, 1),
                new("processed", "INTEGER", true, "0", 0),
            ]
        },
        {
            "credit_decomposition_cache",
            [
                new("credit_key", "TEXT", true, null, 1),
                new("raw_credit", "TEXT", true, null, 0),
                new("primary_artists_json", "TEXT", true, null, 0),
                new("featured_artists_json", "TEXT", true, null, 0),
            ]
        },
        {
            "album_curator_cache",
            [
                new("album_key", "TEXT", true, null, 1),
                new("raw_album", "TEXT", true, null, 0),
                new("curators_json", "TEXT", true, null, 0),
            ]
        },
        {
            "song_artist_connections",
            [
                new("title", "TEXT", true, null, 0),
                new("file_path", "TEXT", true, null, 1),
                new("directory_path", "TEXT", true, null, 0),
                new("album", "TEXT", true, null, 0),
                new("is_collection", "INTEGER", true, null, 0),
                new("artist_name", "TEXT", true, null, 0),
                new("artist_rank_order", "INTEGER", true, null, 2),
                new("artist_type", "TEXT", true, null, 0),
            ]
        },
    };

    [Fact]
    public async Task Migrate_CreatesHistoryTableAndExactlyTheFourAppTables()
    {
        await _database.MigrateAsync();

        using var connection = _database.OpenConnection();
        var tables = QueryStrings(connection,
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;");

        tables.Should().Contain(HistoryTable);
        AppTablesOf(tables).Should().Equal(AppTables);
    }

    [Fact]
    public async Task Migrate_RecordsTheInitialSchemaMigration()
    {
        await _database.MigrateAsync();

        await using var context = _database.CreateContext();
        var applied = await context.Database.GetAppliedMigrationsAsync();

        applied.Should().ContainSingle().Which.Should().EndWith("_InitialSchema");
        (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(ExpectedColumns))]
    public async Task Migrate_CreatesExactColumns(string table, ColumnInfo[] expected)
    {
        await _database.MigrateAsync();

        using var connection = _database.OpenConnection();
        var actual = ReadColumns(connection, table);

        actual.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public async Task Migrate_CreatesTheThreeNamedNonUniqueIndexesWithExactColumnOrder()
    {
        await _database.MigrateAsync();

        using var connection = _database.OpenConnection();
        var indexes = ReadCreatedIndexes(connection, "song_artist_connections");

        indexes.Should().BeEquivalentTo(
            new[]
            {
                new IndexInfo("idx_connections_file_path", false, ["file_path"]),
                new IndexInfo("idx_connections_artist_type", false, ["artist_name", "artist_type"]),
                new IndexInfo("idx_connections_collection", false, ["is_collection", "directory_path", "album"]),
            },
            o => o.WithStrictOrderingFor(i => i.Columns));
    }

    [Theory]
    [InlineData("processing_status")]
    [InlineData("credit_decomposition_cache")]
    [InlineData("album_curator_cache")]
    public async Task Migrate_CreatesNoSecondaryIndexesOnCacheTables(string table)
    {
        await _database.MigrateAsync();

        using var connection = _database.OpenConnection();

        ReadCreatedIndexes(connection, table).Should().BeEmpty();
    }

    [Fact]
    public async Task ProcessingStatus_InsertWithoutProcessed_DefaultsToZero()
    {
        await _database.MigrateAsync();

        using var connection = _database.OpenConnection();
        using (var insert = connection.CreateCommand())
        {
            insert.CommandText = "INSERT INTO processing_status (filename) VALUES ($filename);";
            insert.Parameters.AddWithValue("$filename", "/music/new.mp3");
            insert.ExecuteNonQuery();
        }

        using var select = connection.CreateCommand();
        select.CommandText = "SELECT processed FROM processing_status WHERE filename = $filename;";
        select.Parameters.AddWithValue("$filename", "/music/new.mp3");

        Convert.ToInt64(select.ExecuteScalar()).Should().Be(0);
    }

    [Fact]
    public async Task MigrateDownToZero_DropsAllFourAppTables()
    {
        await _database.MigrateAsync();

        await using (var context = _database.CreateContext())
        {
            await context.GetService<IMigrator>().MigrateAsync(Migration.InitialDatabase);
        }

        using var connection = _database.OpenConnection();
        var tables = QueryStrings(connection,
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;");

        AppTablesOf(tables).Should().BeEmpty();
        QueryStrings(connection, "SELECT MigrationId FROM \"__EFMigrationsHistory\";").Should().BeEmpty();
    }

    /// <summary>Drops EF's own bookkeeping tables (<c>__EFMigrationsHistory</c>, <c>__EFMigrationsLock</c>).</summary>
    private static IEnumerable<string> AppTablesOf(IEnumerable<string> tables) =>
        tables.Where(t => !t.StartsWith(EfInfrastructurePrefix, StringComparison.Ordinal));

    private static List<ColumnInfo> ReadColumns(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT name, type, \"notnull\", dflt_value, pk FROM pragma_table_info($table) ORDER BY cid;";
        command.Parameters.AddWithValue("$table", table);

        var columns = new List<ColumnInfo>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            columns.Add(new ColumnInfo(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt64(2) == 1,
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetInt32(4)));
        }

        return columns;
    }

    private static List<IndexInfo> ReadCreatedIndexes(SqliteConnection connection, string table)
    {
        var indexes = new List<(string Name, bool Unique)>();
        using (var list = connection.CreateCommand())
        {
            list.CommandText = "SELECT name, \"unique\" FROM pragma_index_list($table) WHERE origin = 'c';";
            list.Parameters.AddWithValue("$table", table);
            using var reader = list.ExecuteReader();
            while (reader.Read())
            {
                indexes.Add((reader.GetString(0), reader.GetInt64(1) == 1));
            }
        }

        return indexes
            .Select(i =>
            {
                using var info = connection.CreateCommand();
                info.CommandText = "SELECT name FROM pragma_index_info($index) ORDER BY seqno;";
                info.Parameters.AddWithValue("$index", i.Name);
                return new IndexInfo(i.Name, i.Unique, ReadStrings(info));
            })
            .ToList();
    }

    private static List<string> QueryStrings(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return ReadStrings(command);
    }

    private static List<string> ReadStrings(SqliteCommand command)
    {
        var values = new List<string>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }
}
