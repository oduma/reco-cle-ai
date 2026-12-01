// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #51, Epic #3):
//
//   AddRecommendationsInfrastructure registers
//     IRecommendationHistoryRepository → EfRecommendationHistoryRepository (Scoped, shares the request's
//                                                                         AppDbContext and unit of work)
//     ISuggestionCache                 → InMemorySuggestionCache          (Singleton, process-wide memory)
//   and the full AddInfrastructure graph validates with ValidateOnBuild + ValidateScopes.
//   (TrackEnricher is registered by Sub-Issue #53 together with the gateways it depends on.)
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Common.Abstractions;
using Reco.Application.Recommendations.Abstractions;
using Reco.Domain.Recommendations;
using Reco.Infrastructure.Recommendations;
using Reco.Infrastructure.Tests.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.Recommendations;

public sealed class RecommendationsServiceCollectionExtensionsTests : SqliteTestDatabase
{
    private IConfiguration HookConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["REASONIC_DB_PATH"] = DbPath,
        }).Build();

    private static ServiceProvider BuildProvider(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

    [Fact]
    public void Hook_ReturnsTheSameCollection_AndRegistersTheRepositoryScoped_AndTheCacheAsASingleton()
    {
        var services = new ServiceCollection();

        var result = services.AddRecommendationsInfrastructure(HookConfiguration());

        result.Should().BeSameAs(services);
        services.Should().HaveCount(2);

        var repository = services.Should().ContainSingle(d => d.ServiceType == typeof(IRecommendationHistoryRepository)).Which;
        repository.Lifetime.Should().Be(ServiceLifetime.Scoped);
        repository.ImplementationType.Should().Be(typeof(EfRecommendationHistoryRepository));

        var cache = services.Should().ContainSingle(d => d.ServiceType == typeof(ISuggestionCache)).Which;
        cache.Lifetime.Should().Be(ServiceLifetime.Singleton);
        cache.ImplementationType.Should().Be(typeof(InMemorySuggestionCache));
    }

    [Fact]
    public void AddInfrastructure_ResolvesTheRepository_OnePerScope_UnderStrictValidation()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration()));
        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();

        var a1 = scopeA.ServiceProvider.GetRequiredService<IRecommendationHistoryRepository>();
        var a2 = scopeA.ServiceProvider.GetRequiredService<IRecommendationHistoryRepository>();
        var b = scopeB.ServiceProvider.GetRequiredService<IRecommendationHistoryRepository>();

        a1.Should().BeOfType<EfRecommendationHistoryRepository>();
        a1.Should().BeSameAs(a2);
        a1.Should().NotBeSameAs(b);
    }

    [Fact]
    public void AddInfrastructure_ResolvesOneCacheInstance_AcrossScopesAndTheRoot()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration()));
        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();

        var root = provider.GetRequiredService<ISuggestionCache>();

        root.Should().BeOfType<InMemorySuggestionCache>();
        scopeA.ServiceProvider.GetRequiredService<ISuggestionCache>().Should().BeSameAs(root);
        scopeB.ServiceProvider.GetRequiredService<ISuggestionCache>().Should().BeSameAs(root);

        var track = TrackIdentity.Create("Song", "Artist");
        scopeA.ServiceProvider.GetRequiredService<ISuggestionCache>().MarkAsSuggested([track], TimeSpan.FromHours(1));
        scopeB.ServiceProvider.GetRequiredService<ISuggestionCache>().WasRecentlySuggested(track).Should().BeTrue();
    }

    [Fact]
    public async Task ResolvedRepository_SharesTheScopedContext_SoOneUnitOfWorkCommitsAppendAndTrim()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration()));

        using (var scope = provider.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IRecommendationHistoryRepository>();
            await repository.AppendAsync(
                new[] { "A", "B", "C" }.Select(t => RecommendationHistoryEntry.Create(0, TrackIdentity.Create(t, "Artist"), DateTimeOffset.UtcNow)));
            await repository.TrimAsync(2);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        using (var scope = provider.CreateScope())
        {
            var recent = await scope.ServiceProvider.GetRequiredService<IRecommendationHistoryRepository>().GetRecentAsync(10);
            recent.Select(e => e.Track.Title).Should().Equal("C", "B");
        }
    }
}
