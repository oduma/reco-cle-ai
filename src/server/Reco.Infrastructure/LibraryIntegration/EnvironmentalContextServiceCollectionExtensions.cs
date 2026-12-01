using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.LibraryIntegration.Abstractions;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Zero-collision DI hook for the EnvironmentalContext bounded context's infrastructure (Epic Phase 3C #4).
/// </summary>
internal static class EnvironmentalContextServiceCollectionExtensions
{
    /// <summary>Upper bound for a single geolocation or weather lookup; the gateway degrades to <see langword="null"/> on timeout.</summary>
    internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    /// <summary>User-Agent sent to the geolocation and weather providers.</summary>
    internal const string UserAgent = "Reasonic/1.0";

    /// <summary>Maximum buffered response size; geolocation and weather payloads are a few hundred bytes.</summary>
    internal const long MaxResponseBytes = 64 * 1024;

    /// <summary>
    /// Registers <see cref="EnvironmentalContextGateway"/> as a typed HttpClient (transient) for
    /// <see cref="IEnvironmentalContextGateway"/>, with a <see cref="Timeout"/> request timeout and a
    /// <see cref="UserAgent"/> User-Agent header.
    /// </summary>
    internal static IServiceCollection AddEnvironmentalContextInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        services.AddHttpClient<IEnvironmentalContextGateway, EnvironmentalContextGateway>(client =>
        {
            client.Timeout = Timeout;
            client.MaxResponseContentBufferSize = MaxResponseBytes;
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });
        return services;
    }
}
