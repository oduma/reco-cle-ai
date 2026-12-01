using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Reco.Infrastructure.SettingsAndPrompts;

/// <summary>
/// Zero-collision DI hook for the SettingsAndPrompts bounded context's infrastructure.
/// Owned by Epic Phase 3A #2; registers nothing until that Epic lands.
/// </summary>
internal static class SettingsAndPromptsServiceCollectionExtensions
{
    /// <summary>Registers the SettingsAndPrompts infrastructure adapters (none yet; owned by Epic Phase 3A #2).</summary>
    internal static IServiceCollection AddSettingsAndPromptsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }
}
