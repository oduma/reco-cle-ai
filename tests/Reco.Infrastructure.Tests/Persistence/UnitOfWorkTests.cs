// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #34, Epic #6):
//
//   namespace Reco.Infrastructure.Persistence;
//   internal sealed class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
//   {
//       // null dbContext → ArgumentNullException (ParamName "dbContext")
//       public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
//           => dbContext.SaveChangesAsync(cancellationToken);
//   }
//
// Runs against a migrated temp SQLite file; committed .db files are never touched.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Reco.Application.Common.Abstractions;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Infrastructure.Tests.Persistence;

public sealed class UnitOfWorkTests : IAsyncLifetime
{
    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"reco-uow-test-{Guid.NewGuid():N}.db");

    private string ConnectionString => $"Data Source={_dbPath};Pooling=False";

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { _dbPath, _dbPath + "-journal", _dbPath + "-wal", _dbPath + "-shm" })
        {
            if (File.Exists(path)) File.Delete(path);
        }
        return Task.CompletedTask;
    }

    private static AppSettingEntity NewSetting(string key) => new()
    {
        Key = key,
        Value = "uow-value",
        UpdatedAt = "2026-12-01T00:00:00Z",
    };

    [Fact]
    public void Constructor_NullContext_ThrowsArgumentNullException()
    {
        var act = () => new UnitOfWork(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("dbContext");
    }

    [Fact]
    public async Task SaveChangesAsync_PersistsTrackedChanges_AndReturnsAffectedRowCount()
    {
        const string key = "UOW_TEST_KEY";
        await using (var db = CreateContext())
        {
            IUnitOfWork unitOfWork = new UnitOfWork(db);
            db.Set<AppSettingEntity>().Add(NewSetting(key));

            var affected = await unitOfWork.SaveChangesAsync();

            affected.Should().Be(1);
        }

        await using var verify = CreateContext();
        var row = await verify.Set<AppSettingEntity>().AsNoTracking().SingleOrDefaultAsync(s => s.Key == key);
        row.Should().NotBeNull();
        row!.Value.Should().Be("uow-value");
        row.UpdatedAt.Should().Be("2026-12-01T00:00:00Z");
    }

    [Fact]
    public async Task SaveChangesAsync_CancelledToken_ThrowsOperationCanceledException_AndPersistsNothing()
    {
        const string key = "UOW_CANCELLED_KEY";
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await using (var db = CreateContext())
        {
            IUnitOfWork unitOfWork = new UnitOfWork(db);
            db.Set<AppSettingEntity>().Add(NewSetting(key));

            var act = () => unitOfWork.SaveChangesAsync(cts.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        await using var verify = CreateContext();
        (await verify.Set<AppSettingEntity>().AnyAsync(s => s.Key == key)).Should().BeFalse();
    }
}
