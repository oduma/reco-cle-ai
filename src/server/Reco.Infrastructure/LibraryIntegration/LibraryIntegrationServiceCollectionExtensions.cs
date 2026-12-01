using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.LibraryIntegration.Abstractions;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Zero-collision DI hook for the LibraryIntegration bounded context's infrastructure (Epic Phase 3B #3).
/// </summary>
internal static class LibraryIntegrationServiceCollectionExtensions
{
    /// <summary>Ollama runs on local CPU, so one inference can take minutes.</summary>
    internal static readonly TimeSpan OllamaTimeout = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Registers the LLM gateways as typed HttpClients (transient; they read the scoped
    /// <c>IAppSettingsReader</c> registered by the SettingsAndPrompts hook, so resolve them in a scope).
    /// </summary>
    internal static IServiceCollection AddLibraryIntegrationInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        services.AddHttpClient<IGeminiGateway, GeminiGateway>();
        services.AddHttpClient<IOllamaGateway, OllamaGateway>(client => client.Timeout = OllamaTimeout);
        return services;
    }
}
