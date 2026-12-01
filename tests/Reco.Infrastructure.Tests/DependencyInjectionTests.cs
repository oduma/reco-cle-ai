// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #34, Epic #6):
//
//   namespace Reco.Infrastructure;
//   public static class DependencyInjection
//   {
//       public static IServiceCollection AddInfrastructure(
//           this IServiceCollection services, IConfiguration configuration);
//   }
//
//   * null services       → ArgumentNullException (ParamName "services")
//   * null configuration  → ArgumentNullException (ParamName "configuration")
//   * returns the very same IServiceCollection instance it was given
//   * AddDbContext<AppDbContext>: Sqlite provider,
//       "Data Source={configuration["REASONIC_DB_PATH"] ?? "reasonic.db"}",
//       MigrationsAssembly = typeof(AppDbContext).Assembly.FullName (Reco.Infrastructure)
//   * IUnitOfWork        → UnitOfWork (Reco.Infrastructure.Persistence), Scoped
//   * IDateTimeProvider  → SystemDateTimeProvider (Reco.Infrastructure.Time), Singleton
//   * then calls the 6 per-slice hooks (see SliceHooksTests.cs)
//
// None of these tests opens a database connection.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Common.Abstractions;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Time;

namespace Reco.Infrastructure.Tests;

public sealed class DependencyInjectionTests
{
    private static IConfiguration BuildConfiguration(string? dbPath = null)
    {
        var values = new Dictionary<string, string?>();
        if (dbPath is not null) values["REASONIC_DB_PATH"] = dbPath;
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static ServiceProvider BuildProvider(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });
    }

    // ── Guards ────────────────────────────────────────────────────────────────

    [Fact]
    public void AddInfrastructure_NullServices_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;

        var act = () => services.AddInfrastructure(BuildConfiguration());

        act.Should().Throw<ArgumentNullException>().WithParameterName("services");
    }

    [Fact]
    public void AddInfrastructure_NullConfiguration_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddInfrastructure(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("configuration");
    }

    [Fact]
    public void AddInfrastructure_ReturnsTheSameServiceCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddInfrastructure(BuildConfiguration());

        result.Should().BeSameAs(services);
    }

    // ── AppDbContext ──────────────────────────────────────────────────────────

    [Fact]
    public void AddInfrastructure_WithDbPath_ResolvesSqliteAppDbContextUsingThatPath()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"reco-di-test-{Guid.NewGuid():N}.db");
        using var provider = BuildProvider(BuildConfiguration(dbPath));
        using var scope = provider.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Database.ProviderName.Should().Be("Microsoft.EntityFrameworkCore.Sqlite");
        db.Database.GetConnectionString().Should().Be($"Data Source={dbPath}");
        File.Exists(dbPath).Should().BeFalse("resolving the context must not create the database file");
    }

    [Fact]
    public void AddInfrastructure_WithoutDbPath_FallsBackToReasonicDb()
    {
        using var provider = BuildProvider(BuildConfiguration());
        using var scope = provider.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Only inspect the configured connection string; never open it (it would create
        // reasonic.db in the current working directory).
        db.Database.GetConnectionString().Should().Be("Data Source=reasonic.db");
        ((SqliteConnection)db.Database.GetDbConnection()).DataSource.Should().Be("reasonic.db");
    }

    [Fact]
    public void AddInfrastructure_ConfiguresInfrastructureAsTheMigrationsAssembly()
    {
        using var provider = BuildProvider(BuildConfiguration());
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var options = db.GetService<IDbContextOptions>();
        var relational = RelationalOptionsExtension.Extract(options);

        relational.MigrationsAssembly.Should().Be(typeof(AppDbContext).Assembly.FullName);
        typeof(AppDbContext).Assembly.GetName().Name.Should().Be("Reco.Infrastructure");
    }

    [Fact]
    public void AddInfrastructure_RegistersAppDbContextAsScoped()
    {
        var services = new ServiceCollection();

        services.AddInfrastructure(BuildConfiguration());

        services.Should().ContainSingle(d => d.ServiceType == typeof(AppDbContext))
            .Which.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    // ── IUnitOfWork ───────────────────────────────────────────────────────────

    [Fact]
    public void AddInfrastructure_RegistersUnitOfWorkAsScoped()
    {
        var services = new ServiceCollection();

        services.AddInfrastructure(BuildConfiguration());

        var descriptor = services.Should().ContainSingle(d => d.ServiceType == typeof(IUnitOfWork)).Which;
        descriptor.Lifetime.Should().Be(ServiceLifetime.Scoped);
        descriptor.ImplementationType.Should().Be(typeof(UnitOfWork));
    }

    [Fact]
    public void AddInfrastructure_ResolvesUnitOfWork_OnePerScope()
    {
        using var provider = BuildProvider(BuildConfiguration());
        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();

        var a1 = scopeA.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var a2 = scopeA.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var b = scopeB.ServiceProvider.GetRequiredService<IUnitOfWork>();

        a1.Should().BeOfType<UnitOfWork>();
        a1.Should().BeSameAs(a2);
        a1.Should().NotBeSameAs(b);
    }

    // ── IDateTimeProvider ─────────────────────────────────────────────────────

    [Fact]
    public void AddInfrastructure_RegistersDateTimeProviderAsSingleton()
    {
        var services = new ServiceCollection();

        services.AddInfrastructure(BuildConfiguration());

        var descriptor = services.Should().ContainSingle(d => d.ServiceType == typeof(IDateTimeProvider)).Which;
        descriptor.Lifetime.Should().Be(ServiceLifetime.Singleton);
        descriptor.ImplementationType.Should().Be(typeof(SystemDateTimeProvider));
    }

    [Fact]
    public void AddInfrastructure_ResolvesDateTimeProvider_SameInstanceAcrossScopes()
    {
        using var provider = BuildProvider(BuildConfiguration());
        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();

        var a = scopeA.ServiceProvider.GetRequiredService<IDateTimeProvider>();
        var b = scopeB.ServiceProvider.GetRequiredService<IDateTimeProvider>();

        a.Should().BeOfType<SystemDateTimeProvider>();
        a.Should().BeSameAs(b);
    }
}
