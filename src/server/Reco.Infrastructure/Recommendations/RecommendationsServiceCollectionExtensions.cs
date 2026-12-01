using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Recommendations.Abstractions;

namespace Reco.Infrastructure.Recommendations;

/// <summary>
/// Zero-collision DI hook for the Recommendations bounded context's infrastructure (Epic Phase 3B #3).
/// </summary>
internal static class RecommendationsServiceCollectionExtensions
{
    /// <summary>
    /// Registers the recommendation-history EF Core repository (Scoped, so it shares the request's
    /// <see cref="Persistence.AppDbContext"/> and unit of work) and the in-memory suggestion cache (Singleton, so
    /// its memory spans requests). <c>TrackEnricher</c> is registered with its gateways by Sub-Issue #53.
    /// </summary>
    internal static IServiceCollection AddRecommendationsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        services.AddScoped<IRecommendationHistoryRepository, EfRecommendationHistoryRepository>();
        services.AddSingleton<ISuggestionCache, InMemorySuggestionCache>();
        return services;
    }
}
