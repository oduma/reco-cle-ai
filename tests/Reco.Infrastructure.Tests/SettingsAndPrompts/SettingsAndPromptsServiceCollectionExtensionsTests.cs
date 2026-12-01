// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #41, Epic #2 FR-4.5):
//
//   AddSettingsAndPromptsInfrastructure registers, all Scoped:
//     IAppSettingsRepository → EfAppSettingsRepository
//     IAppSettingsReader     → AppSettingsReader (factory; IConfiguration from the container when
//                              registered, else the configuration passed to the hook)
//     IPromptSetRepository   → EfPromptSetRepository
//   and the full AddInfrastructure graph validates with ValidateOnBuild + ValidateScopes.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests.SettingsAndPrompts;

public sealed class SettingsAndPromptsServiceCollectionExtensionsTests : SqliteTestDatabase
{
    private static readonly SettingKey GeminiApiKey = SettingKey.Create(AppSettingKeys.GeminiApiKey);

    private IConfiguration HookConfiguration(string? geminiKey) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["REASONIC_DB_PATH"] = DbPath,
            [AppSettingKeys.GeminiApiKey] = geminiKey,
        }).Build();

    private static ServiceProvider BuildProvider(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

    [Fact]
    public void Hook_ReturnsTheSameCollection_AndRegistersTheThreeAdaptersAsScoped()
    {
        var services = new ServiceCollection();

        var result = services.AddSettingsAndPromptsInfrastructure(HookConfiguration(null));

        result.Should().BeSameAs(services);
        services.Should().HaveCount(3);

        var repository = services.Should().ContainSingle(d => d.ServiceType == typeof(IAppSettingsRepository)).Which;
        repository.Lifetime.Should().Be(ServiceLifetime.Scoped);
        repository.ImplementationType.Should().Be(typeof(EfAppSettingsRepository));

        var reader = services.Should().ContainSingle(d => d.ServiceType == typeof(IAppSettingsReader)).Which;
        reader.Lifetime.Should().Be(ServiceLifetime.Scoped);
        reader.ImplementationFactory.Should().NotBeNull();

        var promptSets = services.Should().ContainSingle(d => d.ServiceType == typeof(IPromptSetRepository)).Which;
        promptSets.Lifetime.Should().Be(ServiceLifetime.Scoped);
        promptSets.ImplementationType.Should().Be(typeof(EfPromptSetRepository));
    }

    [Fact]
    public void AddInfrastructure_ResolvesEveryAdapter_OnePerScope_UnderStrictValidation()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration(null)));
        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();

        foreach (var (service, implementation) in new[]
                 {
                     (typeof(IAppSettingsRepository), typeof(EfAppSettingsRepository)),
                     (typeof(IAppSettingsReader), typeof(AppSettingsReader)),
                     (typeof(IPromptSetRepository), typeof(EfPromptSetRepository)),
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
    public async Task Reader_WithoutContainerConfiguration_UsesTheConfigurationPassedToTheHook()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration("hook-key")));
        using var scope = provider.CreateScope();

        var reader = scope.ServiceProvider.GetRequiredService<IAppSettingsReader>();

        (await reader.GetStringAsync(GeminiApiKey, "fallback")).Should().Be("hook-key");
    }

    [Fact]
    public async Task Reader_WithContainerConfiguration_PrefersTheHostConfiguration()
    {
        var services = new ServiceCollection();
        var hostConfiguration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [AppSettingKeys.GeminiApiKey] = "host-key",
        }).Build();
        services.AddSingleton<IConfiguration>(hostConfiguration);
        services.AddInfrastructure(HookConfiguration("hook-key"));
        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        var reader = scope.ServiceProvider.GetRequiredService<IAppSettingsReader>();

        (await reader.GetStringAsync(GeminiApiKey, "fallback")).Should().Be("host-key");
    }

    [Fact]
    public async Task ResolvedAdapters_ShareTheScopedContext_SoTheUnitOfWorkCommitsTheirWrites()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(HookConfiguration(null)));
        using (var scope = provider.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IAppSettingsRepository>();
            await repository.UpsertAsync(AppSetting.Create(GeminiApiKey, "stored-key", DateTimeOffset.UtcNow));
            await scope.ServiceProvider.GetRequiredService<Reco.Application.Common.Abstractions.IUnitOfWork>().SaveChangesAsync();
        }

        using var verify = provider.CreateScope();
        var reader = verify.ServiceProvider.GetRequiredService<IAppSettingsReader>();
        (await reader.GetStringAsync(GeminiApiKey, "fallback")).Should().Be("stored-key");
    }
}
