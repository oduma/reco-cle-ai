using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Reco.Infrastructure.Persistence;

namespace Reco.Infrastructure.Tests.SettingsAndPrompts;

/// <summary>
/// Base class for integration tests that need a real, fully migrated temp-file SQLite database.
/// Each test gets its own file; pools are cleared and the files deleted afterwards.
/// </summary>
public abstract class SqliteTestDatabase : IAsyncLifetime
{
    protected SqliteTestDatabase()
    {
        DbPath = Path.Combine(Path.GetTempPath(), $"reco-settings-test-{Guid.NewGuid():N}.db");
    }

    protected string DbPath { get; }

    private string ConnectionString => $"Data Source={DbPath};Pooling=False";

    protected AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { DbPath, DbPath + "-journal", DbPath + "-wal", DbPath + "-shm" })
        {
            if (File.Exists(path)) File.Delete(path);
        }
        return Task.CompletedTask;
    }

    /// <summary>Runs <paramref name="action"/> against a fresh context (e.g. to arrange or verify rows).</summary>
    protected async Task<T> WithContextAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var db = CreateContext();
        return await action(db);
    }

    /// <summary>Runs <paramref name="action"/> against a fresh context and saves its changes.</summary>
    protected async Task ArrangeAsync(Action<AppDbContext> action)
    {
        await using var db = CreateContext();
        action(db);
        await db.SaveChangesAsync();
    }
}
