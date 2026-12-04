using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Tests.Persistence.TestSupport;

[Collection(SqliteTestCollection.Name)]
public sealed class TempSqliteDatabaseTests
{
    [Fact]
    public void Constructor_CreatesUniqueDirectoryUnderTempPath_WithoutCreatingTheDatabaseFile()
    {
        using var first = new TempSqliteDatabase();
        using var second = new TempSqliteDatabase();

        first.DirectoryPath.Should().StartWith(Path.GetTempPath());
        Directory.Exists(first.DirectoryPath).Should().BeTrue();
        first.DirectoryPath.Should().NotBe(second.DirectoryPath);
        Path.GetDirectoryName(first.FilePath).Should().Be(first.DirectoryPath);
        File.Exists(first.FilePath).Should().BeFalse();
    }

    [Fact]
    public void Options_AndConnectionString_TargetTheTempFile()
    {
        using var database = new TempSqliteDatabase();
        using var context = database.CreateContext();

        new SqliteConnectionStringBuilder(database.ConnectionString).DataSource.Should().Be(database.FilePath);
        context.Database.GetDbConnection().DataSource.Should().Be(database.FilePath);
    }

    [Fact]
    public void ContextFactory_CreatesDistinctContextsForTheTempFile()
    {
        using var database = new TempSqliteDatabase();

        using var first = database.ContextFactory.CreateDbContext();
        using var second = database.ContextFactory.CreateDbContext();

        first.Should().NotBeSameAs(second);
        second.Database.GetDbConnection().DataSource.Should().Be(database.FilePath);
    }

    [Fact]
    public async Task MigrateAsync_CreatesTheDatabaseFile()
    {
        using var database = new TempSqliteDatabase();

        await database.MigrateAsync();

        File.Exists(database.FilePath).Should().BeTrue();
    }

    [Fact]
    public void OpenConnection_ReturnsAnOpenConnectionToTheTempFile()
    {
        using var database = new TempSqliteDatabase();

        using var connection = database.OpenConnection();

        connection.State.Should().Be(System.Data.ConnectionState.Open);
        connection.DataSource.Should().Be(database.FilePath);
    }

    [Fact]
    public void Dispose_DeletesDatabaseSidecarsAndDirectory()
    {
        var database = new TempSqliteDatabase();
        using (var connection = database.OpenConnection())
        {
            Execute(connection, "PRAGMA journal_mode=WAL;");
            Execute(connection, "CREATE TABLE t (x INTEGER);");
            Execute(connection, "INSERT INTO t VALUES (1);");
        }

        File.WriteAllText(database.FilePath + "-journal", string.Empty);
        File.Exists(database.FilePath + "-wal").Should().BeTrue("WAL mode must leave a sidecar for this test to be meaningful");

        database.Dispose();

        File.Exists(database.FilePath).Should().BeFalse();
        File.Exists(database.FilePath + "-wal").Should().BeFalse();
        File.Exists(database.FilePath + "-shm").Should().BeFalse();
        File.Exists(database.FilePath + "-journal").Should().BeFalse();
        Directory.Exists(database.DirectoryPath).Should().BeFalse();
    }

    [Fact]
    public void Dispose_WhenNothingWasCreated_RemovesOnlyTheEmptyDirectory()
    {
        var database = new TempSqliteDatabase();

        database.Dispose();

        Directory.Exists(database.DirectoryPath).Should().BeFalse();
    }

    [Fact]
    public void Dispose_WhenDirectoryAlreadyRemoved_DoesNotThrow()
    {
        var database = new TempSqliteDatabase();
        Directory.Delete(database.DirectoryPath);

        var act = database.Dispose;

        act.Should().NotThrow();
    }

    [Fact]
    public void Dispose_CalledTwice_IsIdempotent()
    {
        var database = new TempSqliteDatabase();
        database.Dispose();

        var act = database.Dispose;

        act.Should().NotThrow();
    }

    [Fact]
    public void Dispose_DoesNotDeleteFilesItDidNotCreate()
    {
        var database = new TempSqliteDatabase();
        var foreign = Path.Combine(database.DirectoryPath, "foreign.txt");
        File.WriteAllText(foreign, "keep");

        var act = database.Dispose;

        act.Should().Throw<IOException>("a non-recursive delete must refuse to remove unknown files");
        File.Exists(foreign).Should().BeTrue();

        File.Delete(foreign);
        Directory.Delete(database.DirectoryPath);
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
