// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #50, Epic #3):
//
//   AddSessionHistoryInfrastructure registers
//     ISessionHistoryRepository → EfSessionHistoryRepository (Scoped, shares the request's AppDbContext)
//     SessionContextAssembler   (TryAddScoped: an existing registration wins)
//   and the full AddInfrastructure graph validates with ValidateOnBuild + ValidateScopes.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Common.Abstractions;
using Reco.Application.SessionHistory;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Domain.SessionHistory;
using Reco.Infrastructure.SessionHistory;
using Reco.Infrastructure.Tests.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.SessionHistory;

public sealed class SessionHistoryServiceCollectionExtensionsTests : SqliteTestDatabase
{
    private IConfiguration HookConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["REASONIC_DB_PATH"] = DbPath,
        }).Build();

    private static ServiceProvider BuildProvider(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

    [Fact]
    public void Hook_ReturnsTheSameCollection_AndRegistersTheRepositoryAndAssemblerAsScoped()
    {
        var services = new ServiceCollection();

        var result = services.AddSessionHistoryInfrastructure(HookConfiguration());

        result.Should().BeSameAs(services);
        services.Should().HaveCount(2);

        var repository = services.Should().ContainSingle(d => d.ServiceType == typeof(ISessionHistoryRepository)).Which;
        repository.Lifetime.Should().Be(ServiceLifetime.Scoped);
        repository.ImplementationType.Should().Be(typeof(EfSessionHistoryRepository));

        var assembler = services.Should().ContainSingle(d => d.ServiceType == typeof(SessionContextAssembler)).Which;
        assembler.Lifetime.Should().Be(ServiceLifetime.Scoped);
        assembler.ImplementationType.Should().Be(typeof(SessionContextAssembler));
    }

    [Fact]
    public void Hook_KeepsAnAssemblerRegisteredEarlier()
    {
        var services = new ServiceCollection();
        services.AddTransient<SessionContextAssembler>();

        services.AddSessionHistoryInfrastructure(HookConfiguration());

        services.Should().ContainSingle(d => d.ServiceType == typeof(SessionContextAssembler))
            .Which.Lifetime.Should().Be(ServiceLifetime.Transient);
    }

    [Fact]
    public void AddInfrastructure_ResolvesTheSessionHistoryServices_OnePerScope_UnderStrictValidation()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration()));
        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();

        foreach (var (service, implementation) in new[]
                 {
                     (typeof(ISessionHistoryRepository), typeof(EfSessionHistoryRepository)),
                     (typeof(SessionContextAssembler), typeof(SessionContextAssembler)),
                 })
        {
            var a1 = scopeA.ServiceProvider.GetRequiredService(service);
            var a2 = scopeA.ServiceProvider.GetRequiredService(service);
            var b = scopeB.ServiceProvider.GetRequiredService(service);

            a1.Should().BeOfType(implementation);
            a1.Should().BeSameAs(a2);
            a1.Should().NotBeSameAs(b);
        }
    }

    [Fact]
    public async Task ResolvedRepository_SharesTheScopedContext_SoTheUnitOfWorkCommitsItsWrites()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration()));

        using (var scope = provider.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISessionHistoryRepository>();
            await repository.SaveActiveReplyAsync(ListeningSession.Restore("Default", 11, [11]));
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        var stored = await WithContextAsync(db => Task.FromResult(db.SessionState.Single()));
        stored.Key.Should().Be("active_reply_id:Default");
        stored.Value.Should().Be("11");
    }

    [Fact]
    public async Task ResolvedAssembler_ReadsTheSessionLogThroughTheRepository()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration()));
        using var scope = provider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ISessionHistoryRepository>();
        await repository.AddEventAsync(SessionEvent.CreateUserChat(0, DateTimeOffset.UtcNow, "Default", "hello"));

        var context = await scope.ServiceProvider.GetRequiredService<SessionContextAssembler>().AssembleAsync("Default");

        context.History.Should().ContainSingle().Which.Content.Should().Be("hello");
        context.Preamble.Should().NotBeNull();
    }
}
