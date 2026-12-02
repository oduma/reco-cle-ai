// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #34, Epic #6; extended by Sub-Issue #45, Epic #2 FR-5.4 / AC-1 / AC-9, and by
// Sub-Issue #54, Epic #3 FR-6 / AC-12) -
// composition root smoke test.
//
//   Program.cs registers AddApplication() + AddInfrastructure(configuration); the legacy raw ADO.NET
//   AppSettingsRepository / PromptSetRepository / DiaryRepository / DiaryService are gone. Inside the
//   startup CreateAsyncScope(), right after MigrateAsync(), it sends SeedApplicationSettingsCommand
//   (overrides: GEMINI_API_KEY, CLEMENTINE_DB_PATH from IConfiguration; Epic #83 FR-5 dropped the
//   legacy album-art key, which is never seeded even when still configured) and logs the
//   GEMINI_API_KEY / CLEMENTINE_DB_PATH startup checks through the scoped IAppSettingsReader, using
//   SecretLogFormatter so a key is never logged in full (and a short key never partially).
//
//   * the host boots against REASONIC_DB_PATH and applies all 9 EF Core migrations
//   * the service provider is built with ValidateOnBuild + ValidateScopes in EVERY environment
//     (Epic #83 FR-4.6 / AC-9), not only in Development
//   * IAlbumArtGateway resolves to the Deezer gateway; DEEZER_BASE_URL is seeded into
//     app_setting_defaults and app_settings and a user override survives a reboot
//   * app_setting_defaults and app_settings are seeded with every setting + prompt default
//   * a user-edited value survives a second boot (INSERT-if-missing semantics)
//   * an environment override is seeded only when the key is absent, never overwriting an existing value
//   * GET /health → 200
//   * a request scope resolves MediatR/UoW plumbing, every Application port (Phase 3A and 3B), the
//     provider gateways and every Phase 3B MediatR handler
//   * no legacy Reco.Api.Services / Reco.Api.Models type survives (Phase 3A bridges and Phase 3B
//     orchestration, session, enrichment, album-art and Clementine services are all retired)
//
// DB isolation:
//   builder.UseSetting("REASONIC_DB_PATH", <unique temp file>). WebApplicationFactory feeds
//   UseSetting values into the host configuration, and every consumer of REASONIC_DB_PATH
//   reads it lazily from the final IConfiguration (the AddDbContext options lambda runs when the
//   context is first resolved, after Build). The fixture also proves the
//   isolation: the tracked src/server/Reco.Api/reasonic.db must be byte-identical afterwards
//   and no reasonic.db may appear in the test's working/base directory.
// ─────────────────────────────────────────────────────────────────────────────

using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Commands;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.MusicalDiary.Abstractions;
using Reco.Application.Recommendations;
using Reco.Application.Recommendations.Abstractions;
using Reco.Application.Recommendations.Commands;
using Reco.Application.Recommendations.Models;
using Reco.Application.SessionHistory;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Commands;
using Reco.Application.SessionHistory.Models;
using Reco.Application.SessionHistory.Queries;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.Persistence;

namespace Reco.Api.Tests.Hosting;

/// <summary>
/// Boots <see cref="Program"/> against a temp <c>REASONIC_DB_PATH</c>. Provider keys and the Clementine path
/// default to empty so a developer's real values never leak into the host; <paramref name="settings"/> may
/// override them. When <paramref name="ownsDatabase"/> is <see langword="false"/> the DB file is left on disk
/// (for multi-boot tests that manage its lifetime themselves).
/// </summary>
public sealed class CompositionRootFactory(
    string? dbPath = null,
    IReadOnlyDictionary<string, string>? settings = null,
    bool ownsDatabase = true) : WebApplicationFactory<Program>
{
    public string DbPath { get; } =
        dbPath ?? Path.Combine(Path.GetTempPath(), $"reco-host-test-{Guid.NewGuid():N}.db");

    /// <summary>Every formatted log message written by the host (startup included).</summary>
    public ConcurrentQueue<string> Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("REASONIC_DB_PATH", DbPath);

        // Never let a developer's real provider keys or Clementine path leak into this host
        // (Program.cs logs the key state at startup and seeds these values into the DB).
        builder.UseSetting(AppSettingKeys.GeminiApiKey, string.Empty);

        builder.UseSetting(AppSettingKeys.ClementineDbPath, string.Empty);
        foreach (var (key, value) in settings ?? new Dictionary<string, string>())
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureLogging(logging => logging.AddProvider(new CapturingLoggerProvider(Logs)));
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqliteConnection.ClearAllPools();
        if (ownsDatabase) DeleteDatabaseFiles(DbPath);
    }

    public static void DeleteDatabaseFiles(string dbPath)
    {
        foreach (var path in new[] { dbPath, dbPath + "-journal", dbPath + "-wal", dbPath + "-shm" })
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private sealed class CapturingLoggerProvider(ConcurrentQueue<string> sink) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new CapturingLogger(sink);

        public void Dispose()
        {
        }
    }

    private sealed class CapturingLogger(ConcurrentQueue<string> sink) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => sink.Enqueue(formatter(state, exception));
    }
}

/// <summary>Tiny raw-SQLite probe used only to inspect what the host wrote (tests, not production code).</summary>
internal static class DbProbe
{
    public static async Task<object?> ScalarAsync(string dbPath, string sql, params (string Name, object Value)[] parameters)
    {
        await using var conn = new SqliteConnection($"Data Source={dbPath};Pooling=False");
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value);
        return await cmd.ExecuteScalarAsync();
    }

    public static async Task<HashSet<string>> KeysAsync(string dbPath, string table)
    {
        await using var conn = new SqliteConnection($"Data Source={dbPath};Pooling=False");
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT key FROM {table};";
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync()) keys.Add(reader.GetString(0));
        return keys;
    }

    public static Task<object?> SettingAsync(string dbPath, string key) =>
        ScalarAsync(dbPath, "SELECT value FROM app_settings WHERE key = $key;", ("$key", key));

    public static Task<object?> SetSettingAsync(string dbPath, string key, string value) =>
        ScalarAsync(dbPath, "UPDATE app_settings SET value = $value WHERE key = $key;", ("$key", key), ("$value", value));
}

public sealed class CompositionRootTests : IAsyncLifetime
{
    private const int ExpectedMigrationCount = 9;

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
    [InlineData(typeof(IAppSettingsRepository))]
    [InlineData(typeof(IAppSettingsReader))]
    [InlineData(typeof(IPromptSetRepository))]
    [InlineData(typeof(IDiaryRepository))]
    [InlineData(typeof(IGeminiGateway))]
    [InlineData(typeof(IOllamaGateway))]
    [InlineData(typeof(IAlbumArtGateway))]
    [InlineData(typeof(IClementineLibraryGateway))]
    [InlineData(typeof(IClementineLauncherGateway))]
    [InlineData(typeof(ISessionHistoryRepository))]
    [InlineData(typeof(IRecommendationHistoryRepository))]
    [InlineData(typeof(ISuggestionCache))]
    [InlineData(typeof(SessionContextAssembler))]
    [InlineData(typeof(TrackEnricher))]
    [InlineData(typeof(IRequestHandler<GetRecommendationsCommand, GetRecommendationsResult>))]
    [InlineData(typeof(IRequestHandler<AddTracksToPlaylistCommand, ClementineLaunchResult>))]
    [InlineData(typeof(IRequestHandler<LogTrackEventCommand, LogTrackEventResult>))]
    [InlineData(typeof(IRequestHandler<BustSessionMemoryCommand>))]
    [InlineData(typeof(IRequestHandler<SetActiveReplyCommand, bool>))]
    [InlineData(typeof(IRequestHandler<GetSessionMemoryQuery, MemoryWindow>))]
    [InlineData(typeof(IRequestHandler<GetSessionHistoryQuery, SessionHistorySnapshot>))]
    [InlineData(typeof(IRequestHandler<GetReplySuggestionsQuery, TrackEnrichmentResult?>))]
    public async Task RequestScope_ResolvesService(Type serviceType)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var service = scope.ServiceProvider.GetService(serviceType);

        service.Should().NotBeNull($"{serviceType.Name} must be registered by the composition root");
    }

    [Fact]
    public void LegacyServiceAndModelTypes_AreGone()
    {
        var legacyTypes = typeof(Program).Assembly.GetTypes()
            .Where(t => t.Namespace is "Reco.Api.Services" or "Reco.Api.Models")
            .Select(t => t.Name);

        legacyTypes.Should().BeEmpty(
            "AC-1/AC-11: every feature goes through MediatR handlers, EF Core repositories and Infrastructure gateways");
    }

    [Fact]
    public async Task Host_AppliesAllMigrations_ToTheConfiguredTempDatabase()
    {
        File.Exists(_factory.DbPath).Should().BeTrue("the host must create the DB at REASONIC_DB_PATH");

        var count = await DbProbe.ScalarAsync(_factory.DbPath, "SELECT COUNT(*) FROM __EFMigrationsHistory;");

        Convert.ToInt32(count).Should().Be(ExpectedMigrationCount);
    }

    [Fact]
    public async Task RequestScope_ResolvesTheDeezerAlbumArtGateway()
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var gateway = scope.ServiceProvider.GetRequiredService<IAlbumArtGateway>();

        gateway.GetType().FullName.Should().Be("Reco.Infrastructure.LibraryIntegration.DeezerAlbumArtGateway");
    }

    [Fact]
    public async Task Host_SeedsDeezerBaseUrl_IntoAppSettingDefaultsAndAppSettings()
    {
        const string expected = "https://api.deezer.com/search/album";

        (await DbProbe.ScalarAsync(_factory.DbPath, "SELECT value FROM app_setting_defaults WHERE key = $key;",
            ("$key", AppSettingKeys.DeezerBaseUrl))).Should().Be(expected);
        (await DbProbe.SettingAsync(_factory.DbPath, AppSettingKeys.DeezerBaseUrl)).Should().Be(expected);
    }

    [Fact]
    public async Task Host_SeedsEveryDefault_IntoAppSettingDefaultsAndAppSettings()
    {
        var expectedKeys = SettingDefaults.All.Keys.Concat(PromptDefaults.All.Keys).ToList();

        var defaults = await DbProbe.KeysAsync(_factory.DbPath, "app_setting_defaults");
        var settings = await DbProbe.KeysAsync(_factory.DbPath, "app_settings");

        defaults.Should().BeEquivalentTo(expectedKeys);
        settings.Should().Contain(expectedKeys);
        (await DbProbe.SettingAsync(_factory.DbPath, AppSettingKeys.ClementineExePath))
            .Should().Be(SettingDefaults.ClementineExePath);
    }

    [Fact]
    public async Task Host_WithBlankEnvironmentOverrides_SeedsNoSecretsOrClementinePath()
    {
        var settings = await DbProbe.KeysAsync(_factory.DbPath, "app_settings");

        settings.Should().NotContain([AppSettingKeys.GeminiApiKey, AppSettingKeys.ClementineDbPath]);
    }

    [Fact]
    public void Host_WithoutGeminiKey_LogsNotSetWarning_AndMissingClementinePath()
    {
        _factory.Logs.Should().Contain(m => m.StartsWith("GEMINI_API_KEY is not set."));
        _factory.Logs.Should().Contain(m => m.Contains("Clementine database copy not found at (not set)"));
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

/// <summary>Multi-boot seeding semantics and the startup log checks (Sub-Issue #45).</summary>
public sealed class CompositionRootSeedingTests : IDisposable
{
    private const string LegacyLastFmKeyName = "LASTFM_API_KEY";

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"reco-host-seed-test-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        CompositionRootFactory.DeleteDatabaseFiles(_dbPath);
    }

    private CompositionRootFactory Boot(IReadOnlyDictionary<string, string>? settings = null)
    {
        var factory = new CompositionRootFactory(_dbPath, settings, ownsDatabase: false);
        _ = factory.Services; // runs migrations + seeding + startup checks
        return factory;
    }

    [Fact]
    public async Task SecondBoot_PreservesUserEditedValues_AndDoesNotReapplyMigrations()
    {
        await using (Boot())
        {
        }

        await DbProbe.SetSettingAsync(_dbPath, AppSettingKeys.GeminiModel, "user-chosen-model");
        await DbProbe.SetSettingAsync(_dbPath, AppSettingKeys.DeezerBaseUrl, "https://deezer.mirror.test/search/album");

        await using (Boot())
        {
        }

        (await DbProbe.SettingAsync(_dbPath, AppSettingKeys.GeminiModel)).Should().Be("user-chosen-model");
        (await DbProbe.SettingAsync(_dbPath, AppSettingKeys.DeezerBaseUrl)).Should().Be("https://deezer.mirror.test/search/album");
        (await DbProbe.ScalarAsync(_dbPath, "SELECT value FROM app_setting_defaults WHERE key = $key;",
            ("$key", AppSettingKeys.DeezerBaseUrl))).Should().Be(SettingDefaults.All[AppSettingKeys.DeezerBaseUrl]);
        Convert.ToInt32(await DbProbe.ScalarAsync(_dbPath, "SELECT COUNT(*) FROM __EFMigrationsHistory;")).Should().Be(9);
        (await DbProbe.ScalarAsync(_dbPath, "SELECT value FROM app_setting_defaults WHERE key = $key;",
            ("$key", AppSettingKeys.GeminiModel))).Should().Be(SettingDefaults.All[AppSettingKeys.GeminiModel]);
    }

    [Fact]
    public async Task EnvironmentOverrides_AreSeededOnlyWhenAbsent_AndNeverOverwriteExistingValues()
    {
        var clementineDb = Path.Combine(Path.GetTempPath(), $"reco-missing-clementine-{Guid.NewGuid():N}.db");

        await using (Boot(new Dictionary<string, string>
        {
            [AppSettingKeys.GeminiApiKey] = "first-gemini-key-123",
            [LegacyLastFmKeyName] = "first-lastfm-key-123",
            [AppSettingKeys.ClementineDbPath] = clementineDb,
        }))
        {
        }

        (await DbProbe.SettingAsync(_dbPath, AppSettingKeys.GeminiApiKey)).Should().Be("first-gemini-key-123");
        (await DbProbe.SettingAsync(_dbPath, LegacyLastFmKeyName)).Should().BeNull("the legacy album-art key is never seeded");
        (await DbProbe.SettingAsync(_dbPath, AppSettingKeys.ClementineDbPath)).Should().Be(clementineDb);

        await using (Boot(new Dictionary<string, string>
        {
            [AppSettingKeys.GeminiApiKey] = "second-gemini-key-456",
            [LegacyLastFmKeyName] = "second-lastfm-key-456",
            [AppSettingKeys.ClementineDbPath] = "/somewhere/else.db",
        }))
        {
        }

        (await DbProbe.SettingAsync(_dbPath, AppSettingKeys.GeminiApiKey)).Should().Be("first-gemini-key-123");
        (await DbProbe.SettingAsync(_dbPath, LegacyLastFmKeyName)).Should().BeNull("the legacy album-art key is never seeded");
        (await DbProbe.SettingAsync(_dbPath, AppSettingKeys.ClementineDbPath)).Should().Be(clementineDb);
        (await DbProbe.KeysAsync(_dbPath, "app_settings")).Should().NotContain(k => k.StartsWith("LASTFM", StringComparison.OrdinalIgnoreCase));
        (await DbProbe.KeysAsync(_dbPath, "app_setting_defaults")).Should().NotContain(k => k.StartsWith("LASTFM", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task StartupLog_LongGeminiKey_LogsOnlyAShortPrefix_AndMissingClementineFile()
    {
        const string key = "AIzaSyFakeLongGeminiKey000";
        var clementineDb = Path.Combine(Path.GetTempPath(), $"reco-missing-clementine-{Guid.NewGuid():N}.db");

        await using var factory = Boot(new Dictionary<string, string>
        {
            [AppSettingKeys.GeminiApiKey] = key,
            [AppSettingKeys.ClementineDbPath] = clementineDb,
        });

        factory.Logs.Should().Contain("GEMINI_API_KEY configured (AIza…)");
        factory.Logs.Should().NotContain(m => m.Contains(key));
        factory.Logs.Should().Contain(m => m.Contains($"Clementine database copy not found at {clementineDb}"));
    }

    [Fact]
    public async Task StartupLog_ShortGeminiKey_NeverLogsAnySubstring_AndExistingClementineFileIsFound()
    {
        const string key = "short7!";
        var clementineDb = Path.Combine(Path.GetTempPath(), $"reco-present-clementine-{Guid.NewGuid():N}.db");
        await File.WriteAllTextAsync(clementineDb, string.Empty);
        try
        {
            await using var factory = Boot(new Dictionary<string, string>
            {
                [AppSettingKeys.GeminiApiKey] = key,
                [AppSettingKeys.ClementineDbPath] = clementineDb,
            });

            factory.Logs.Should().Contain("GEMINI_API_KEY configured (set)");
            factory.Logs.Should().NotContain(m => m.Contains("shor"));
            factory.Logs.Should().Contain($"Clementine database copy found at {clementineDb}");
        }
        finally
        {
            File.Delete(clementineDb);
        }
    }
}

/// <summary>
/// Epic #83 FR-4.6 / AC-9: the composition root builds the container with ValidateOnBuild + ValidateScopes in
/// every environment, so a captive dependency fails the boot even in Production (where ASP.NET Core would
/// otherwise skip validation).
/// </summary>
public sealed class CompositionRootValidationTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"reco-host-validation-test-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        CompositionRootFactory.DeleteDatabaseFiles(_dbPath);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task CaptiveScopedDependency_FailsTheBoot_InEveryEnvironment(string environment)
    {
        await using var root = new CompositionRootFactory(_dbPath);
        await using var factory = root.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureServices(services => services.AddSingleton<CaptiveSingleton>());
        });

        var act = () => factory.Services;

        act.Should().Throw<AggregateException>()
            .WithInnerException<InvalidOperationException>()
            .WithMessage($"*Cannot consume scoped service*{nameof(IUnitOfWork)}*from singleton*{nameof(CaptiveSingleton)}*");
    }

    [Fact]
    public async Task ValidGraph_BootsInProduction()
    {
        await using var root = new CompositionRootFactory(_dbPath);
        await using var factory = root.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = factory.CreateClient();

        (await client.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private sealed class CaptiveSingleton(IUnitOfWork unitOfWork)
    {
        public IUnitOfWork UnitOfWork { get; } = unitOfWork;
    }
}