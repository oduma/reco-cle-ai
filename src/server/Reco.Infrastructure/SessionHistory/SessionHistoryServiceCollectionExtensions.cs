using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Reco.Infrastructure.SessionHistory;

/// <summary>
/// Zero-collision DI hook for the SessionHistory bounded context's infrastructure.
/// Owned by Epic Phase 3B #3; registers nothing until that Epic lands.
/// </summary>
internal static class SessionHistoryServiceCollectionExtensions
{
    /// <summary>Registers the SessionHistory infrastructure adapters (none yet; owned by Epic Phase 3B #3).</summary>
    internal static IServiceCollection AddSessionHistoryInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }
}
