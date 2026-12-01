using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reco.Application.SessionHistory;
using Reco.Application.SessionHistory.Abstractions;

namespace Reco.Infrastructure.SessionHistory;

/// <summary>
/// Zero-collision DI hook for the SessionHistory bounded context's infrastructure (Epic Phase 3B #3).
/// </summary>
internal static class SessionHistoryServiceCollectionExtensions
{
    /// <summary>
    /// Registers the SessionHistory EF Core repository (Scoped, so it shares the request's
    /// <see cref="Persistence.AppDbContext"/> and unit of work) and the <see cref="SessionContextAssembler"/>.
    /// </summary>
    internal static IServiceCollection AddSessionHistoryInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        services.AddScoped<ISessionHistoryRepository, EfSessionHistoryRepository>();
        services.TryAddScoped<SessionContextAssembler>();
        return services;
    }
}
