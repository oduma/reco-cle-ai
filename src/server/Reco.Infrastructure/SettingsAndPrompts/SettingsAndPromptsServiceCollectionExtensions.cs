using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.SettingsAndPrompts.Abstractions;

namespace Reco.Infrastructure.SettingsAndPrompts;

/// <summary>
/// Zero-collision DI hook for the SettingsAndPrompts bounded context's infrastructure (Epic Phase 3A #2).
/// </summary>
internal static class SettingsAndPromptsServiceCollectionExtensions
{
    /// <summary>
    /// Registers the SettingsAndPrompts EF Core adapters, all Scoped so they share the request's
    /// <see cref="Persistence.AppDbContext"/> and unit of work.
    /// </summary>
    internal static IServiceCollection AddSettingsAndPromptsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IAppSettingsRepository, EfAppSettingsRepository>();
        services.AddScoped<IPromptSetRepository, EfPromptSetRepository>();

        // Prefer the host's IConfiguration (WebApplication registers it); standalone containers such as
        // DependencyInjectionTests do not, so fall back to the configuration handed to the hook.
        services.AddScoped<IAppSettingsReader>(sp => new AppSettingsReader(
            sp.GetRequiredService<IAppSettingsRepository>(),
            sp.GetService<IConfiguration>() ?? configuration));

        return services;
    }
}
