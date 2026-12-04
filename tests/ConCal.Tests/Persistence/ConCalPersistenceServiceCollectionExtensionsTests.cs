using ConCal.Abstractions;
using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConCalPersistenceServiceCollectionExtensionsTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new("configured", "output");

    public void Dispose() => _database.Dispose();

    [Fact]
    public void AddConCalPersistence_NullServices_ThrowsArgumentNullException()
    {
        var act = () => ConCalPersistenceServiceCollectionExtensions.AddConCalPersistence(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("services");
    }

    [Fact]
    public void AddConCalPersistence_ReturnsTheSameCollectionForChaining()
    {
        var services = new ServiceCollection();

        services.AddConCalPersistence().Should().BeSameAs(services);
    }

    [Fact]
    public void ComposedWithConfiguration_ResolvesReaderAndSingletonStore()
    {
        using var provider = PersistenceServiceProviderFactory.Build(_database);

        provider.GetRequiredService<IClementineLibraryReader>().Should().BeOfType<ClementineLibraryReader>();
        var store = provider.GetRequiredService<IConnectionsStore>();
        store.Should().BeOfType<ConnectionsStore>();
        provider.GetRequiredService<IConnectionsStore>().Should().BeSameAs(store);
        provider.GetRequiredService<IClementineLibraryReader>()
            .Should().BeSameAs(provider.GetRequiredService<IClementineLibraryReader>());
    }

    [Fact]
    public void ComposedWithConfiguration_ContextFactoryIsASingletonUsingTheConfiguredOutputPath()
    {
        using var provider = PersistenceServiceProviderFactory.Build(_database);

        var factory = provider.GetRequiredService<IDbContextFactory<ConCalDbContext>>();
        provider.GetRequiredService<IDbContextFactory<ConCalDbContext>>().Should().BeSameAs(factory);
        using var context = factory.CreateDbContext();
        var builder = new SqliteConnectionStringBuilder(context.Database.GetConnectionString());
        builder.DataSource.Should().Be(_database.FilePath);
        builder.Mode.Should().Be(SqliteOpenMode.ReadWriteCreate);
        builder.DefaultTimeout.Should().Be(30);
    }

    [Fact]
    public async Task ResolvedStore_InitializeAsync_CreatesTheDatabaseAtTheConfiguredPath()
    {
        Directory.Exists(Path.GetDirectoryName(_database.FilePath)).Should().BeFalse();
        using var provider = PersistenceServiceProviderFactory.Build(_database);
        var store = provider.GetRequiredService<IConnectionsStore>();

        await store.InitializeAsync();
        await store.SyncProcessingStatusAsync(["a.mp3"]);

        File.Exists(_database.FilePath).Should().BeTrue();
        await using var context = _database.CreateContext();
        (await context.ProcessingStatus.Select(p => p.Filename).ToListAsync()).Should().Equal("a.mp3");
    }

    [Fact]
    public async Task ResolvedStore_PaddedConfiguredPath_StillTargetsTheTrimmedFile()
    {
        using var provider = PersistenceServiceProviderFactory.Build("  " + _database.FilePath + "  ", _database.DirectoryPath);

        await provider.GetRequiredService<IConnectionsStore>().InitializeAsync();

        File.Exists(_database.FilePath).Should().BeTrue();
    }

    [Fact]
    public void AddConCalPersistence_CalledTwice_DoesNotDuplicateReaderOrStore()
    {
        var services = new ServiceCollection();

        services.AddConCalPersistence().AddConCalPersistence();

        services.Count(d => d.ServiceType == typeof(IClementineLibraryReader)).Should().Be(1);
        services.Count(d => d.ServiceType == typeof(IConnectionsStore)).Should().Be(1);
        services.Should().ContainSingle(d => d.ServiceType == typeof(IConnectionsStore))
            .Which.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }
}
