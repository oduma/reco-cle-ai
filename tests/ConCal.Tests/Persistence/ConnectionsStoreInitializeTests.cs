using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStoreInitializeTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public void Constructor_NullContextFactory_ThrowsArgumentNullException()
    {
        var act = () => new ConnectionsStore(null!, ConnectionsStoreTestFactory.OptionsFor(_database.FilePath));

        act.Should().Throw<ArgumentNullException>().WithParameterName("contextFactory");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new ConnectionsStore(_database.ContextFactory, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("options");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task InitializeAsync_BlankOutputPath_ThrowsInvalidOperationException(string path)
    {
        var store = new ConnectionsStore(_database.ContextFactory, ConnectionsStoreTestFactory.OptionsFor(path));

        var act = () => store.InitializeAsync();

        await act.Should().ThrowAsync<InvalidOperationException>();
        File.Exists(_database.FilePath).Should().BeFalse();
    }

    [Fact]
    public async Task InitializeAsync_NestedMissingDirectory_CreatesDirectoryAndDatabase()
    {
        using var nested = new TempSqliteDatabase("a", "b");
        Directory.Exists(Path.GetDirectoryName(nested.FilePath)).Should().BeFalse();

        await ConnectionsStoreTestFactory.Create(nested).InitializeAsync();

        Path.GetDirectoryName(nested.FilePath).Should().EndWith(Path.Combine("a", "b"));
        File.Exists(nested.FilePath).Should().BeTrue();
        (await ReadJournalModeAsync(nested)).Should().Be("wal");
    }

    [Fact]
    public async Task InitializeAsync_PaddedOutputPath_IsTrimmed()
    {
        using var nested = new TempSqliteDatabase("padded");
        var store = new ConnectionsStore(
            nested.ContextFactory, ConnectionsStoreTestFactory.OptionsFor("  " + nested.FilePath + "  "));

        await store.InitializeAsync();

        File.Exists(nested.FilePath).Should().BeTrue();
    }

    [Fact]
    public async Task InitializeAsync_AppliesMigrations_AndEnablesWal()
    {
        await ConnectionsStoreTestFactory.Create(_database).InitializeAsync();

        (await ReadJournalModeAsync(_database)).Should().Be("wal");
        (await CountMigrationHistoryRowsAsync()).Should().Be(1);
        await using var context = _database.CreateContext();
        (await context.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task InitializeAsync_CalledTwice_IsIdempotentAndPreservesRowsAndWal()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);
        await store.InitializeAsync();
        await _database.SeedProcessingStatusAsync(("a.mp3", 1), ("b.mp3", 0));

        await store.InitializeAsync();

        (await ReadJournalModeAsync(_database)).Should().Be("wal");
        (await CountMigrationHistoryRowsAsync()).Should().Be(1);
        (await store.GetSummaryAsync()).TotalSongs.Should().Be(2);
    }

    [Fact]
    public async Task InitializeAsync_CancelledToken_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => ConnectionsStoreTestFactory.Create(_database).InitializeAsync(cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void EnsureDatabaseDirectory_NestedPath_CreatesAndReturnsTheDirectory()
    {
        var directory = Path.Combine(_database.DirectoryPath, "x");
        var path = Path.Combine(directory, "music_connections.db");

        try
        {
            var result = ConnectionsStore.EnsureDatabaseDirectory(path);

            result.Should().Be(directory);
            Directory.Exists(directory).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(directory, recursive: false);
        }
    }

    [Fact]
    public void EnsureDatabaseDirectory_BareFileName_ResolvesAgainstTheCurrentDirectory()
    {
        var result = ConnectionsStore.EnsureDatabaseDirectory("music_connections.db");

        result.Should().Be(Path.GetDirectoryName(Path.GetFullPath("music_connections.db")));
        Directory.Exists(result).Should().BeTrue();
    }

    [Fact]
    public void EnsureDatabaseDirectory_FileSystemRoot_HasNoDirectoryAndReturnsNull()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;

        var result = ConnectionsStore.EnsureDatabaseDirectory(root);

        result.Should().BeNull();
    }

    private static async Task<string> ReadJournalModeAsync(TempSqliteDatabase database)
    {
        await using var connection = database.OpenConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA journal_mode;";
        return (string)(await command.ExecuteScalarAsync())!;
    }

    private async Task<long> CountMigrationHistoryRowsAsync()
    {
        await using var connection = _database.OpenConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM \"__EFMigrationsHistory\";";
        return (long)(await command.ExecuteScalarAsync())!;
    }
}
