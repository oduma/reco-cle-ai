using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Reco.Infrastructure.Persistence;

namespace Reco.Infrastructure.Tests.Persistence;

/// <summary>
/// Pins the migration inventory: the 8 pre-existing migrations plus the additive Epic #83
/// <c>CleanupLastFmSettings</c> migration (last), in ascending order, discovered from the Infrastructure assembly.
/// The connection is never opened, but a unique temp path is used and cleaned up regardless.
/// </summary>
public sealed class MigrationInventoryTests : IDisposable
{
    private static readonly string[] ExpectedMigrationIds =
    [
        "20260506182629_InitialSchema",
        "20260506182637_CleanupRenamedPromptKeys",
        "20260508110734_Phase17_RecommendationHistory",
        "20260508120000_Phase19_AppSettingDefaults",
        "20260603000001_Phase21_PromptSets",
        "20260603000002_Phase21_ResolveSessionMemoryToken",
        "20260603000003_Phase22_ExtractResponseFormatAppendix",
        "20261201234834_AddSessionEventChatMode",
        "20261202200054_CleanupLastFmSettings",
    ];

    private readonly string _dbPath =
        Path.Combine(Path.GetTempPath(), $"reco-migration-inventory-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath)) File.Delete(_dbPath);
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_dbPath};Pooling=False")
            .Options);

    [Fact]
    public void GetMigrations_ReturnsExactlyTheNineMigrationIdsInAscendingOrder()
    {
        using var db = CreateContext();

        var migrations = db.Database.GetMigrations().ToList();

        migrations.Should().Equal(ExpectedMigrationIds);
        migrations.Should().BeInAscendingOrder(StringComparer.Ordinal);
        migrations.Should().HaveCount(9);
        migrations[^1].Should().EndWith("_CleanupLastFmSettings");
    }

    [Fact]
    public void Model_HasNoPendingModelChanges()
    {
        using var db = CreateContext();

        db.Database.HasPendingModelChanges().Should().BeFalse();
    }

    [Fact]
    public void MigrationsAssembly_IsRecoInfrastructure()
    {
        using var db = CreateContext();

        var migrationsAssembly = db.GetService<IMigrationsAssembly>();

        migrationsAssembly.Assembly.GetName().Name.Should().Be("Reco.Infrastructure");
        migrationsAssembly.Assembly.Should().BeSameAs(typeof(AppDbContext).Assembly);
        migrationsAssembly.Migrations.Keys.Should().Equal(ExpectedMigrationIds);
        migrationsAssembly.ModelSnapshot.Should().NotBeNull();
        migrationsAssembly.ModelSnapshot!.GetType().Assembly.Should().BeSameAs(typeof(AppDbContext).Assembly);
    }
}
