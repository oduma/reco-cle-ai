using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Zero-collision DI hook for the LibraryIntegration bounded context's infrastructure.
/// Owned by Epic Phase 3B #3; registers nothing until that Epic lands.
/// </summary>
internal static class LibraryIntegrationServiceCollectionExtensions
{
    /// <summary>Registers the LibraryIntegration infrastructure adapters (none yet; owned by Epic Phase 3B #3).</summary>
    internal static IServiceCollection AddLibraryIntegrationInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }
}
