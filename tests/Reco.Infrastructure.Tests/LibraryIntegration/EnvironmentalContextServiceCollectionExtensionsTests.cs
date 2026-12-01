// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #60, Epic #4 Phase 3C FR-2.3 / AC-5):
//
//   AddEnvironmentalContextInfrastructure registers the typed HttpClient
//     IEnvironmentalContextGateway → EnvironmentalContextGateway (transient)
//   whose named client (nameof(IEnvironmentalContextGateway), the typed-client name) has a 5 s timeout and
//   sends "User-Agent: Reasonic/1.0", buffering at most 64 KB of response content. It resolves from a standalone container under
//   ValidateOnBuild + ValidateScopes and returns the same IServiceCollection instance.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class EnvironmentalContextServiceCollectionExtensionsTests
{
    private static IConfiguration EmptyConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection().Build();

    private static ServiceProvider BuildProvider(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

    [Fact]
    public void Hook_ReturnsTheSameCollection_AndRegistersTheGatewayAsTransient()
    {
        var services = new ServiceCollection();

        var result = services.AddEnvironmentalContextInfrastructure(EmptyConfiguration());

        result.Should().BeSameAs(services);
        services.Should().ContainSingle(d => d.ServiceType == typeof(IEnvironmentalContextGateway))
            .Which.Lifetime.Should().Be(ServiceLifetime.Transient);
        services.Should().Contain(d => d.ServiceType == typeof(IHttpClientFactory));
    }

    [Fact]
    public void Gateway_ResolvesToEnvironmentalContextGateway_UnderStrictValidation()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddEnvironmentalContextInfrastructure(EmptyConfiguration());

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IEnvironmentalContextGateway>()
            .Should().BeOfType<EnvironmentalContextGateway>();
        provider.GetRequiredService<IEnvironmentalContextGateway>()
            .Should().BeOfType<EnvironmentalContextGateway>("the gateway captures no scoped service");
    }

    [Fact]
    public void NamedClient_HasAFiveSecondTimeout_AndTheReasonicUserAgent()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddEnvironmentalContextInfrastructure(EmptyConfiguration());

        using var provider = BuildProvider(services);
        // AddHttpClient<TClient, TImplementation> names the client after TClient (the service interface).
        using var client = provider.GetRequiredService<IHttpClientFactory>()
            .CreateClient(nameof(IEnvironmentalContextGateway));

        client.Timeout.Should().Be(TimeSpan.FromSeconds(5));
        EnvironmentalContextServiceCollectionExtensions.Timeout.Should().Be(TimeSpan.FromSeconds(5));
        client.DefaultRequestHeaders.UserAgent.ToString().Should().Be("Reasonic/1.0");
        EnvironmentalContextServiceCollectionExtensions.UserAgent.Should().Be("Reasonic/1.0");
        client.MaxResponseContentBufferSize.Should().Be(64 * 1024);
        EnvironmentalContextServiceCollectionExtensions.MaxResponseBytes.Should().Be(64 * 1024);
    }

    [Fact]
    public void ResolvedGateway_HoldsTheConfiguredHttpClient()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddEnvironmentalContextInfrastructure(EmptyConfiguration());

        using var provider = BuildProvider(services);
        var gateway = provider.GetRequiredService<IEnvironmentalContextGateway>();
        var client = (HttpClient)gateway.GetType()
            .GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Single(f => f.FieldType == typeof(HttpClient))
            .GetValue(gateway)!;

        client.Timeout.Should().Be(TimeSpan.FromSeconds(5));
        client.DefaultRequestHeaders.UserAgent.ToString().Should().Be("Reasonic/1.0");
        client.MaxResponseContentBufferSize.Should().Be(64 * 1024);
    }
}
