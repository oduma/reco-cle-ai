// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #34, Epic #6) - composition root smoke test.
//
//   Program.cs registers:  builder.Services.AddApplication();
//                          builder.Services.AddInfrastructure(builder.Configuration);
//   in place of the inline AddDbContext<AppDbContext>, keeping every legacy registration,
//   seeding, startup checks, middleware and /health unchanged.
//
//   * the host boots against REASONIC_DB_PATH and applies all 7 EF Core migrations
//   * GET /health → 200
//   * a request scope resolves ISender (MediatR), IDomainEventDispatcher, IUnitOfWork,
//     IDateTimeProvider, AppDbContext and the legacy Reco.Api.Services.IAppSettingsService
//
// DB isolation:
//   builder.UseSetting("REASONIC_DB_PATH", <unique temp file>). WebApplicationFactory feeds
//   UseSetting values into the host configuration, and every consumer of REASONIC_DB_PATH
//   reads it lazily from the final IConfiguration: the AddDbContext options lambda runs when
//   the context is first resolved (after Build), and the legacy ADO.NET repositories
//   (AppSettingsRepository, SessionHistoryRepository, PromptSetRepository, DiaryRepository)
//   take IConfiguration via DI and are constructed after Build. The fixture also proves the
//   isolation: the tracked src/server/Reco.Api/reasonic.db must be byte-identical afterwards
//   and no reasonic.db may appear in the test's working/base directory.
// ─────────────────────────────────────────────────────────────────────────────

using System.Net;
using System.Security.Cryptography;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reco.Api.Services;
using Reco.Application.Common.Abstractions;
using Reco.Infrastructure.Persistence;

namespace Reco.Api.Tests.Hosting;

public sealed class CompositionRootFactory : WebApplicationFactory<Program>
{
    public string DbPath { get; } =
        Path.Combine(Path.GetTempPath(), $"reco-host-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("REASONIC_DB_PATH", DbPath);

        // Never let a developer's real provider keys or Clementine path leak into this host
        // (Program.cs logs a key prefix at startup and seeds these values into the DB).
        builder.UseSetting("GEMINI_API_KEY", string.Empty);
        builder.UseSetting("LASTFM_API_KEY", string.Empty);
        builder.UseSetting("CLEMENTINE_DB_PATH", string.Empty);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { DbPath, DbPath + "-journal", DbPath + "-wal", DbPath + "-shm" })
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}

public sealed class CompositionRootTests : IAsyncLifetime
{
    private const int ExpectedMigrationCount = 7;

    private readonly CompositionRootFactory _factory = new();
    private readonly string? _trackedRepoDb = FindTrackedRepoDb();
    private string? _trackedRepoDbHashBefore;
    private bool _cwdDbExistedBefore;
    private bool _baseDirDbExistedBefore;

    public Task InitializeAsync()
    {
        _trackedRepoDbHashBefore = HashOrNull(_trackedRepoDb);
        _cwdDbExistedBefore = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "reasonic.db"));
        _baseDirDbExistedBefore = File.Exists(Path.Combine(AppContext.BaseDirectory, "reasonic.db"));
        _ = _factory.Services; // boots the host (migrations + seeding run here)
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Host_Boots_AndHealthEndpointReturns200()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData(typeof(ISender))]
    [InlineData(typeof(IDomainEventDispatcher))]
    [InlineData(typeof(IUnitOfWork))]
    [InlineData(typeof(IDateTimeProvider))]
    [InlineData(typeof(AppDbContext))]
    [InlineData(typeof(IAppSettingsService))]
    public async Task RequestScope_ResolvesService(Type serviceType)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var service = scope.ServiceProvider.GetService(serviceType);

        service.Should().NotBeNull($"{serviceType.Name} must be registered by the composition root");
    }

    [Fact]
    public async Task Host_AppliesAllMigrations_ToTheConfiguredTempDatabase()
    {
        File.Exists(_factory.DbPath).Should().BeTrue("the host must create the DB at REASONIC_DB_PATH");

        await using var conn = new SqliteConnection($"Data Source={_factory.DbPath};Pooling=False");
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM __EFMigrationsHistory;";

        Convert.ToInt32(await cmd.ExecuteScalarAsync()).Should().Be(ExpectedMigrationCount);
    }

    [Fact]
    public async Task Host_AppDbContext_PointsAtTheConfiguredTempDatabase()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        ((SqliteConnection)db.Database.GetDbConnection()).DataSource.Should().Be(_factory.DbPath);
    }

    [Fact]
    public async Task Host_DoesNotTouchAnyRepositoryOrWorkingDirectoryDatabase()
    {
        using var client = _factory.CreateClient();
        (await client.GetAsync("/health")).EnsureSuccessStatusCode();

        HashOrNull(_trackedRepoDb).Should().Be(_trackedRepoDbHashBefore,
            "the tracked src/server/Reco.Api/reasonic.db must never be modified by tests");
        if (!_cwdDbExistedBefore)
            File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "reasonic.db")).Should().BeFalse();
        if (!_baseDirDbExistedBefore)
            File.Exists(Path.Combine(AppContext.BaseDirectory, "reasonic.db")).Should().BeFalse();
    }

    private static string? FindTrackedRepoDb()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "src", "server", "Reco.Api", "reasonic.db");
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    private static string? HashOrNull(string? path)
    {
        if (path is null || !File.Exists(path)) return null;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
