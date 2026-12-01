using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Reco.Infrastructure.MusicalDiary;

/// <summary>
/// Zero-collision DI hook for the MusicalDiary bounded context's infrastructure.
/// Owned by Epic Phase 3A #2; registers nothing until that Epic lands.
/// </summary>
internal static class MusicalDiaryServiceCollectionExtensions
{
    /// <summary>Registers the MusicalDiary infrastructure adapters (none yet; owned by Epic Phase 3A #2).</summary>
    internal static IServiceCollection AddMusicalDiaryInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }
}
