using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.MusicalDiary.Abstractions;

namespace Reco.Infrastructure.MusicalDiary;

/// <summary>
/// Zero-collision DI hook for the MusicalDiary bounded context's infrastructure (Epic Phase 3A #2).
/// </summary>
internal static class MusicalDiaryServiceCollectionExtensions
{
    /// <summary>
    /// Registers the MusicalDiary EF Core adapter, Scoped so it shares the request's
    /// <see cref="Persistence.AppDbContext"/> and unit of work.
    /// </summary>
    internal static IServiceCollection AddMusicalDiaryInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        services.AddScoped<IDiaryRepository, EfDiaryRepository>();
        return services;
    }
}
