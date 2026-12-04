using System.Data;
using System.Reflection;
using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConCalDbContextFactoryTests
{
    private const string DesignTimeFileName = "music_connections.db";

    [Fact]
    public void CreateDbContext_UsesTheDesignTimeDataSource()
    {
        using var context = new ConCalDbContextFactory().CreateDbContext([]);

        context.Database.GetDbConnection().DataSource.Should().Be(DesignTimeFileName);
        new SqliteConnectionStringBuilder(context.Database.GetConnectionString()).DataSource
            .Should().Be(DesignTimeFileName);
    }

    [Fact]
    public void CreateDbContext_UsesTheConCalAssemblyForMigrations()
    {
        using var context = new ConCalDbContextFactory().CreateDbContext([]);

        var options = context.GetService<IDbContextOptions>();
        var migrationsAssembly = RelationalOptionsExtension.Extract(options).MigrationsAssembly;

        migrationsAssembly.Should().Be(typeof(ConCalDbContext).Assembly.FullName);
        new AssemblyName(migrationsAssembly!).Name.Should().Be("ConCal");
    }

    [Fact]
    public void CreateDbContext_DoesNotOpenAConnectionOrCreateAFile()
    {
        var cwdFile = Path.Combine(Directory.GetCurrentDirectory(), DesignTimeFileName);
        var existedBefore = File.Exists(cwdFile);

        using (var context = new ConCalDbContextFactory().CreateDbContext([]))
        {
            context.Database.GetDbConnection().State.Should().Be(ConnectionState.Closed);
        }

        File.Exists(cwdFile).Should().Be(existedBefore, "creating the design-time context must not touch the disk");
    }

    [Fact]
    public void CreateDbContext_ReturnsAFreshContextPerCall()
    {
        var factory = new ConCalDbContextFactory();

        using var first = factory.CreateDbContext([]);
        using var second = factory.CreateDbContext(["--ignored"]);

        first.Should().NotBeSameAs(second);
    }
}
