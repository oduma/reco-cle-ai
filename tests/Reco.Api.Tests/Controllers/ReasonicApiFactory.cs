// ─────────────────────────────────────────────────────────────────────────────
// Shared WebApplicationFactory for the Settings / Prompt Sets / Diary HTTP tests (Sub-Issue #44).
//
//   * every factory gets its own temp REASONIC_DB_PATH (deleted on dispose), so the tracked
//     src/server/Reco.Api/reasonic.db is never touched (same isolation as CompositionRootFactory)
//   * GEMINI_API_KEY is a fixed fake value (never a developer's real key); Program.cs seeds it into
//     app_settings at startup, which lets the tests prove that GET /api/settings returns it unmasked
//     (Localhost Policy A1/A2)
//   * a legacy LASTFM_API_KEY is still present in configuration (as on machines upgraded from the
//     Last.fm era) to prove Program.cs no longer seeds it (Epic #83 FR-5)
//   * IGeminiGateway / IOllamaGateway / IAlbumArtGateway and the Clementine library + launcher gateways
//     are replaced with NSubstitute fakes, so no provider is called and no process is ever launched
//     (defaults: empty local library, no album art, successful launch)
//   * IEnvironmentalContextGateway (Phase 3C) is a fake too, so no test reaches geo.kamero.ai or
//     Open-Meteo (default: no location, i.e. the degraded all-null context)
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Domain.LibraryIntegration;
using Reco.Infrastructure.Persistence;

namespace Reco.Api.Tests.Controllers;

public sealed class ReasonicApiFactory : WebApplicationFactory<Program>
{
    public const string GeminiApiKey = "fake-gemini-key-for-http-tests";
    public const string LegacyAlbumArtKey = "fake-legacy-lastfm-key-for-http-tests";

    public string DbPath { get; } =
        Path.Combine(Path.GetTempPath(), $"reco-http-test-{Guid.NewGuid():N}.db");

    public IGeminiGateway Gemini { get; } = Substitute.For<IGeminiGateway>();

    public IOllamaGateway Ollama { get; } = Substitute.For<IOllamaGateway>();

    public IAlbumArtGateway AlbumArt { get; } = Substitute.For<IAlbumArtGateway>();

    public IClementineLibraryGateway ClementineLibrary { get; } = Substitute.For<IClementineLibraryGateway>();

    public IClementineLauncherGateway ClementineLauncher { get; } = Substitute.For<IClementineLauncherGateway>();

    public IEnvironmentalContextGateway EnvironmentalContext { get; } = Substitute.For<IEnvironmentalContextGateway>();

    public ReasonicApiFactory()
    {
        EnvironmentalContext.GetLocationAsync(default).ReturnsForAnyArgs((GeoLocation?)null);
        AlbumArt.GetAlbumArtUrlsAsync(default!, default).ReturnsForAnyArgs(
            ci => (IReadOnlyList<string?>)new string?[ci.Arg<IReadOnlyList<Reco.Domain.Recommendations.TrackIdentity>>().Count]);
        ClementineLibrary.LoadInventoryAsync(default).ReturnsForAnyArgs(Array.Empty<LocalTrackRecord>());
        ClementineLauncher.AddToPlaylistAsync(default!, default).ReturnsForAnyArgs(ClementineLaunchResult.Success);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("REASONIC_DB_PATH", DbPath);
        builder.UseSetting("GEMINI_API_KEY", GeminiApiKey);
        builder.UseSetting("LASTFM_API_KEY", LegacyAlbumArtKey);
        builder.UseSetting("CLEMENTINE_DB_PATH", string.Empty);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IGeminiGateway>();
            services.RemoveAll<IOllamaGateway>();
            services.AddScoped(_ => Gemini);
            services.AddScoped(_ => Ollama);
            services.RemoveAll<IAlbumArtGateway>();
            services.RemoveAll<IClementineLibraryGateway>();
            services.RemoveAll<IClementineLauncherGateway>();
            services.AddScoped(_ => AlbumArt);
            services.AddScoped(_ => ClementineLibrary);
            services.AddScoped(_ => ClementineLauncher);
            services.RemoveAll<IEnvironmentalContextGateway>();
            services.AddScoped(_ => EnvironmentalContext);
        });
    }

    /// <summary>Runs <paramref name="seed"/> against the host's <see cref="AppDbContext"/> and commits it.</summary>
    public async Task SeedAsync(Action<AppDbContext> seed)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        seed(db);
        await db.SaveChangesAsync();
    }

    /// <summary>Runs a read-only query against the host's <see cref="AppDbContext"/>.</summary>
    public async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await query(db);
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
