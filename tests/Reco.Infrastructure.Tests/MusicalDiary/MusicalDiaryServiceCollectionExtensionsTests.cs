// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #42, Epic #2 FR-4.5):
//
//   AddMusicalDiaryInfrastructure registers IDiaryRepository → EfDiaryRepository (Scoped), so it shares
//   the request's AppDbContext with IUnitOfWork; the full AddInfrastructure graph validates with
//   ValidateOnBuild + ValidateScopes.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.Common.Abstractions;
using Reco.Application.MusicalDiary.Abstractions;
using Reco.Domain.MusicalDiary;
using Reco.Infrastructure.MusicalDiary;
using Reco.Infrastructure.Tests.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.MusicalDiary;

public sealed class MusicalDiaryServiceCollectionExtensionsTests : SqliteTestDatabase
{
    private IConfiguration HookConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["REASONIC_DB_PATH"] = DbPath,
        }).Build();

    private static ServiceProvider BuildProvider(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

    [Fact]
    public void Hook_ReturnsTheSameCollection_AndRegistersTheRepositoryAsScoped()
    {
        var services = new ServiceCollection();

        var result = services.AddMusicalDiaryInfrastructure(HookConfiguration());

        result.Should().BeSameAs(services);
        var descriptor = services.Should().ContainSingle().Which;
        descriptor.ServiceType.Should().Be(typeof(IDiaryRepository));
        descriptor.ImplementationType.Should().Be(typeof(EfDiaryRepository));
        descriptor.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddInfrastructure_ResolvesTheRepository_OnePerScope_UnderStrictValidation()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration()));
        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();

        var a1 = scopeA.ServiceProvider.GetRequiredService<IDiaryRepository>();
        var a2 = scopeA.ServiceProvider.GetRequiredService<IDiaryRepository>();
        var b = scopeB.ServiceProvider.GetRequiredService<IDiaryRepository>();

        a1.Should().BeOfType<EfDiaryRepository>();
        a1.Should().BeSameAs(a2);
        a1.Should().NotBeSameAs(b);
    }

    [Fact]
    public async Task ResolvedRepository_SharesTheScopedContext_SoTheUnitOfWorkCommitsItsWrites()
    {
        var date = DiaryDate.Parse("2026-11-20");
        var createdAt = new DateTimeOffset(2026, 12, 1, 10, 30, 0, TimeSpan.Zero);
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration()));

        using (var scope = provider.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IDiaryRepository>();
            await repository.SaveAsync(DiaryEntry.Create(date, "Dear diary.", new DateOnly(2026, 12, 1), createdAt, false));
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        using var verify = provider.CreateScope();
        var stored = await verify.ServiceProvider.GetRequiredService<IDiaryRepository>().GetAsync(date);
        stored!.Content.Should().Be("Dear diary.");
    }
}
