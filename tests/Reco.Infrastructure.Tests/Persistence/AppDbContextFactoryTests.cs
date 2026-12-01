using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Reco.Infrastructure.Persistence;

namespace Reco.Infrastructure.Tests.Persistence;

/// <summary>
/// Verifies the design-time factory's configuration only. These tests never open the
/// connection or migrate, so no real <c>reasonic.db</c> is ever created or touched.
/// </summary>
public sealed class AppDbContextFactoryTests
{
    [Fact]
    public void CreateDbContext_UsesSqliteProvider()
    {
        using var db = new AppDbContextFactory().CreateDbContext([]);

        db.Database.ProviderName.Should().Be("Microsoft.EntityFrameworkCore.Sqlite");
        db.Database.IsSqlite().Should().BeTrue();
    }

    [Fact]
    public void CreateDbContext_ConnectionStringDataSourceIsReasonicDb()
    {
        using var db = new AppDbContextFactory().CreateDbContext([]);

        var builder = new SqliteConnectionStringBuilder(db.Database.GetConnectionString());

        builder.DataSource.Should().Be("reasonic.db");
    }

    [Fact]
    public void CreateDbContext_MigrationsAssemblyIsRecoInfrastructure()
    {
        using var db = new AppDbContextFactory().CreateDbContext([]);

        var options = db.GetService<IDbContextOptions>();
        var relational = RelationalOptionsExtension.Extract(options);

        relational.MigrationsAssembly.Should().Be(typeof(AppDbContext).Assembly.FullName);
        db.GetService<IMigrationsAssembly>().Assembly.GetName().Name.Should().Be("Reco.Infrastructure");
    }

    [Fact]
    public void CreateDbContext_DoesNotOpenTheConnection()
    {
        using var db = new AppDbContextFactory().CreateDbContext([]);

        db.Database.GetDbConnection().State.Should().Be(System.Data.ConnectionState.Closed);
    }
}
