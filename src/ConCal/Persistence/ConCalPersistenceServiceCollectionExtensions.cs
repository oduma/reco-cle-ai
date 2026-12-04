using ConCal.Abstractions;
using ConCal.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace ConCal.Persistence;

/// <summary>DI registration for the ConCal persistence adapters (Epic #95 FR-9).</summary>
public static class ConCalPersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Registers a singleton <see cref="IDbContextFactory{TContext}"/> whose connection string is resolved lazily from
    /// <see cref="ConCalOptions"/>, plus singleton <see cref="IClementineLibraryReader"/> and
    /// <see cref="IConnectionsStore"/>. The store must be a singleton so its write lock serialises every writer.
    /// Does not register configuration; the composition root also calls <c>AddConCalConfiguration</c>.
    /// </summary>
    public static IServiceCollection AddConCalPersistence(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddDbContextFactory<ConCalDbContext>((serviceProvider, builder) =>
            builder.UseSqlite(OutputDbConnectionString.Build(
                serviceProvider.GetRequiredService<IOptions<ConCalOptions>>().Value.Database.OutputDbPath)));
        services.TryAddSingleton<IClementineLibraryReader, ClementineLibraryReader>();
        services.TryAddSingleton<IConnectionsStore, ConnectionsStore>();
        return services;
    }
}
