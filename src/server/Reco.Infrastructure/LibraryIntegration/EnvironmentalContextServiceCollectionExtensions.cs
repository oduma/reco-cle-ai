using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Zero-collision DI hook for the EnvironmentalContext bounded context's infrastructure.
/// Owned by Epic Phase 3C #4; registers nothing until that Epic lands.
/// </summary>
internal static class EnvironmentalContextServiceCollectionExtensions
{
    /// <summary>Registers the EnvironmentalContext infrastructure adapters (none yet; owned by Epic Phase 3C #4).</summary>
    internal static IServiceCollection AddEnvironmentalContextInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }
}
