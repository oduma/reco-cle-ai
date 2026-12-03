using ConCal.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Tests.Persistence.TestSupport;

/// <summary>
/// A real SQLite database file in a unique directory under <see cref="Path.GetTempPath"/>, shared by every
/// persistence test. The file is created lazily by the first connection or migration. Disposal clears the
/// connection pools and deletes only the files and the directory this fixture created.
/// </summary>
internal sealed class TempSqliteDatabase : IDisposable
{
    private const string DatabaseFileName = "music_connections.db";

    private static readonly string[] SidecarSuffixes = ["-wal", "-shm", "-journal"];

    private bool _disposed;

    public TempSqliteDatabase()
    {
        DirectoryPath = Path.Combine(Path.GetTempPath(), "concal-db-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DirectoryPath);
        FilePath = Path.Combine(DirectoryPath, DatabaseFileName);
        ConnectionString = new SqliteConnectionStringBuilder { DataSource = FilePath }.ToString();
        Options = new DbContextOptionsBuilder<ConCalDbContext>()
            .UseSqlite(ConnectionString)
            .Options;
        ContextFactory = new FixedOptionsDbContextFactory(Options);
    }

    /// <summary>The unique directory that holds the database file and its sidecars.</summary>
    public string DirectoryPath { get; }

    /// <summary>The absolute path of the database file.</summary>
    public string FilePath { get; }

    public string ConnectionString { get; }

    public DbContextOptions<ConCalDbContext> Options { get; }

    public IDbContextFactory<ConCalDbContext> ContextFactory { get; }

    public ConCalDbContext CreateContext() => new(Options);

    /// <summary>Creates the schema by applying every migration.</summary>
    public async Task MigrateAsync()
    {
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    /// <summary>Opens a raw connection for <c>pragma_*</c> and other SQL-level assertions.</summary>
    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SqliteConnection.ClearAllPools();

        DeleteIfExists(FilePath);
        foreach (var suffix in SidecarSuffixes)
        {
            DeleteIfExists(FilePath + suffix);
        }

        if (Directory.Exists(DirectoryPath))
        {
            Directory.Delete(DirectoryPath, recursive: false);
        }
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private sealed class FixedOptionsDbContextFactory(DbContextOptions<ConCalDbContext> options)
        : IDbContextFactory<ConCalDbContext>
    {
        public ConCalDbContext CreateDbContext() => new(options);
    }
}
