using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Reco.Infrastructure.Recommendations;

/// <summary>
/// Zero-collision DI hook for the Recommendations bounded context's infrastructure.
/// Owned by Epic Phase 3B #3; registers nothing until that Epic lands.
/// </summary>
internal static class RecommendationsServiceCollectionExtensions
{
    /// <summary>Registers the Recommendations infrastructure adapters (none yet; owned by Epic Phase 3B #3).</summary>
    internal static IServiceCollection AddRecommendationsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }
}
