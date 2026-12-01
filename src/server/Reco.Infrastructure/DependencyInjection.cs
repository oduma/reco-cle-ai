using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Common.Abstractions;
using Reco.Infrastructure.LibraryIntegration;
using Reco.Infrastructure.MusicalDiary;
using Reco.Infrastructure.Persistence;
using Reco.Infrastructure.Recommendations;
using Reco.Infrastructure.SessionHistory;
using Reco.Infrastructure.SettingsAndPrompts;
using Reco.Infrastructure.Time;

namespace Reco.Infrastructure;

/// <summary>Registers the Infrastructure layer (persistence, clock and per-slice adapters).</summary>
public static class DependencyInjection
{
    private const string DbPathKey = "REASONIC_DB_PATH";
    private const string DefaultDbPath = "reasonic.db";

    /// <summary>
    /// Adds the SQLite <see cref="AppDbContext"/>, <see cref="IUnitOfWork"/>,
    /// <see cref="IDateTimeProvider"/> and every bounded-context infrastructure hook.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // The DB path is read lazily so host-level overrides applied after registration still win.
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(
            $"Data Source={configuration[DbPathKey] ?? DefaultDbPath}",
            sqlite => sqlite.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        // Per-slice hooks: each Phase 3 Epic owns exactly one of these calls.
        services.AddSettingsAndPromptsInfrastructure(configuration);
        services.AddMusicalDiaryInfrastructure(configuration);
        services.AddRecommendationsInfrastructure(configuration);
        services.AddSessionHistoryInfrastructure(configuration);
        services.AddLibraryIntegrationInfrastructure(configuration);
        services.AddEnvironmentalContextInfrastructure(configuration);

        return services;
    }
}
