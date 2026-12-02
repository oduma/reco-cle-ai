using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.Recommendations;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Zero-collision DI hook for the LibraryIntegration bounded context's infrastructure (Epic Phase 3B #3).
/// </summary>
internal static class LibraryIntegrationServiceCollectionExtensions
{
    /// <summary>Ollama runs on local CPU, so one inference can take minutes.</summary>
    internal static readonly TimeSpan OllamaTimeout = TimeSpan.FromMinutes(5);

    /// <summary>Upper bound for a single album-art lookup; the gateway degrades to <see langword="null"/> on timeout.</summary>
    internal static readonly TimeSpan AlbumArtTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Maximum buffered album-art search response; Deezer returns at most a few KB for <c>limit=3</c>.</summary>
    internal const long AlbumArtMaxResponseBytes = 64 * 1024;

    /// <summary>User-Agent sent to the album-art provider.</summary>
    internal const string UserAgent = "Reasonic/1.0";

    /// <summary>
    /// Registers the provider gateways and their process-wide state:
    /// <list type="bullet">
    /// <item>Singletons holding no scoped dependencies: <see cref="AlbumArtCache"/>,
    /// <see cref="ClementineInventoryCache"/> and <see cref="IProcessLauncher"/>.</item>
    /// <item>Typed HttpClients (transient) for Gemini, Ollama and Deezer album art
    /// (<see cref="IAlbumArtGateway"/>: <see cref="AlbumArtTimeout"/>, <see cref="AlbumArtMaxResponseBytes"/>,
    /// <see cref="UserAgent"/>).</item>
    /// <item>Scoped Clementine library/launcher gateways and <see cref="TrackEnricher"/>.</item>
    /// </list>
    /// The gateways read the scoped <c>IAppSettingsReader</c> registered by the SettingsAndPrompts hook,
    /// so resolve them in a scope.
    /// </summary>
    internal static IServiceCollection AddLibraryIntegrationInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        services.AddSingleton<AlbumArtCache>();
        services.AddSingleton<ClementineInventoryCache>();
        services.AddSingleton<IProcessLauncher, SystemProcessLauncher>();

        services.AddHttpClient<IGeminiGateway, GeminiGateway>();
        services.AddHttpClient<IOllamaGateway, OllamaGateway>(client => client.Timeout = OllamaTimeout);
        services.AddHttpClient<IAlbumArtGateway, DeezerAlbumArtGateway>(client =>
        {
            client.Timeout = AlbumArtTimeout;
            client.MaxResponseContentBufferSize = AlbumArtMaxResponseBytes;
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });

        services.AddScoped<IClementineLibraryGateway, ClementineLibraryGateway>();
        services.AddScoped<IClementineLauncherGateway, ClementineLauncherGateway>();
        services.TryAddScoped<TrackEnricher>();
        return services;
    }
}
