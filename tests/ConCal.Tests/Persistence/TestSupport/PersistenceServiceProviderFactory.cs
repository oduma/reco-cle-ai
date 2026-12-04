using ConCal.Configuration;
using ConCal.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ConCal.Tests.Persistence.TestSupport;

/// <summary>
/// Composes Phase 1 <c>AddConCalConfiguration</c> with <see cref="ConCalPersistenceServiceCollectionExtensions.AddConCalPersistence"/>
/// over in-memory configuration whose output path is the temp database, validating scopes and the graph on build.
/// </summary>
internal static class PersistenceServiceProviderFactory
{
    public static ServiceProvider Build(TempSqliteDatabase database) => Build(database.FilePath, database.DirectoryPath);

    public static ServiceProvider Build(string outputDbPath, string scratchDirectory)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:ClementineDbPath"] = Path.Combine(scratchDirectory, "clementine.db"),
                ["Database:OutputDbPath"] = outputDbPath,
            })
            .Build();

        return new ServiceCollection()
            .AddConCalConfiguration(configuration)
            .AddConCalPersistence()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }
}
