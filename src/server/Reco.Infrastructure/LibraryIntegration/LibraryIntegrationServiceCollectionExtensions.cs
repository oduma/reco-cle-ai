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

    /// <summary>
    /// Registers the provider gateways and their process-wide state:
    /// <list type="bullet">
    /// <item>Singletons holding no scoped dependencies: <see cref="LastFmArtCache"/>,
    /// <see cref="ClementineInventoryCache"/> and <see cref="IProcessLauncher"/>.</item>
    /// <item>Typed HttpClients (transient) for Gemini, Ollama and Last.fm.</item>
    /// <item>Scoped Clementine library/launcher gateways and <see cref="TrackEnricher"/>.</item>
    /// </list>
    /// The gateways read the scoped <c>IAppSettingsReader</c> registered by the SettingsAndPrompts hook,
    /// so resolve them in a scope.
    /// </summary>
    internal static IServiceCollection AddLibraryIntegrationInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        services.AddSingleton<LastFmArtCache>();
        services.AddSingleton<ClementineInventoryCache>();
        services.AddSingleton<IProcessLauncher, SystemProcessLauncher>();

        services.AddHttpClient<IGeminiGateway, GeminiGateway>();
        services.AddHttpClient<IOllamaGateway, OllamaGateway>(client => client.Timeout = OllamaTimeout);
        services.AddHttpClient<ILastFmGateway, LastFmGateway>();

        services.AddScoped<IClementineLibraryGateway, ClementineLibraryGateway>();
        services.AddScoped<IClementineLauncherGateway, ClementineLauncherGateway>();
        services.TryAddScoped<TrackEnricher>();
        return services;
    }
}
