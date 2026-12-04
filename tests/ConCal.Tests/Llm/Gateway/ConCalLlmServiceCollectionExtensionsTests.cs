using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Llm;
using ConCal.Llm.Resilience;
using ConCal.Llm.Transport;
using ConCal.Tests.Llm.TestSupport;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Issue #121 / Epic #96 AC-14 (FR-8.1): <c>AddConCalLlm</c> registers every collaborator as a TryAdd singleton,
/// composes with <c>AddConCalConfiguration</c> and a guard, and never registers options or the guard itself.
/// </summary>
public class ConCalLlmServiceCollectionExtensionsTests
{
    private static IConfiguration Configuration() =>
        new ConfigurationBuilder().AddInMemoryCollection(GatewayComposition.BaseSettings()).Build();

    private static ServiceCollection ComposedServices(IGeminiApiKeyGuard? guard = null)
    {
        var services = new ServiceCollection();
        services.AddConCalConfiguration(Configuration());
        services.AddSingleton(guard ?? GatewayComposition.GuardReturning(GatewayComposition.SentinelKey));
        return services;
    }

    [Fact]
    public void ExtensionsType_IsPublicStatic()
    {
        var type = typeof(ConCalLlmServiceCollectionExtensions);

        type.IsPublic.Should().BeTrue();
        (type.IsAbstract && type.IsSealed).Should().BeTrue();
    }

    [Fact]
    public void AddConCalLlm_NullServices_Throws()
    {
        var act = () => ConCalLlmServiceCollectionExtensions.AddConCalLlm(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("services");
    }

    [Fact]
    public void AddConCalLlmSeam_NullServices_Throws()
    {
        var act = () => ConCalLlmServiceCollectionExtensions.AddConCalLlm(null!, () => RecordingHttpMessageHandler.Success());

        act.Should().Throw<ArgumentNullException>().WithParameterName("services");
    }

    [Fact]
    public void AddConCalLlmSeam_NullHandlerFactory_Throws()
    {
        var act = () => new ServiceCollection().AddConCalLlm(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("primaryHandlerFactory");
    }

    [Fact]
    public void AddConCalLlm_ReturnsSameCollection()
    {
        var services = new ServiceCollection();

        services.AddConCalLlm().Should().BeSameAs(services);
        services.AddConCalLlm(() => RecordingHttpMessageHandler.Success()).Should().BeSameAs(services);
    }

    [Theory]
    [InlineData(typeof(TimeProvider))]
    [InlineData(typeof(IJitterSource))]
    [InlineData(typeof(RequestThrottler))]
    [InlineData(typeof(LlmResilientExecutor))]
    [InlineData(typeof(IGeminiContentTransport))]
    [InlineData(typeof(IConCalLlmGateway))]
    public void AddConCalLlm_RegistersEachServiceOnce_AsSingleton_EvenWhenCalledTwice(Type serviceType)
    {
        var services = new ServiceCollection();

        services.AddConCalLlm();
        services.AddConCalLlm();

        services.Where(d => d.ServiceType == serviceType).Should().ContainSingle()
            .Which.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Theory]
    [InlineData(typeof(TimeProvider))]
    [InlineData(typeof(IJitterSource))]
    [InlineData(typeof(RequestThrottler))]
    [InlineData(typeof(LlmResilientExecutor))]
    [InlineData(typeof(IGeminiContentTransport))]
    [InlineData(typeof(IConCalLlmGateway))]
    public void AddConCalLlmSeam_RegistersEachServiceOnce_AsSingleton(Type serviceType)
    {
        var services = new ServiceCollection();

        services.AddConCalLlm(() => RecordingHttpMessageHandler.Success());
        services.AddConCalLlm(() => RecordingHttpMessageHandler.Success());

        services.Where(d => d.ServiceType == serviceType).Should().ContainSingle()
            .Which.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddConCalLlm_DoesNotRegisterOptionsOrGuard()
    {
        var services = new ServiceCollection();

        services.AddConCalLlm();
        services.AddConCalLlm(() => RecordingHttpMessageHandler.Success());

        services.Should().NotContain(d => d.ServiceType == typeof(IGeminiApiKeyGuard));
        services.Should().NotContain(d => d.ServiceType == typeof(IOptions<ConCalOptions>));
        services.Should().NotContain(d => d.ServiceType == typeof(IConfigureOptions<ConCalOptions>));
        services.Should().NotContain(d => d.ServiceType == typeof(IValidateOptions<ConCalOptions>));
    }

    [Fact]
    public void PublicAddConCalLlm_ComposesWithConfigurationAndGuard_ResolvingSingletons()
    {
        var services = ComposedServices();
        services.AddConCalLlm();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var first = provider.GetRequiredService<IConCalLlmGateway>();
        var second = provider.GetRequiredService<IConCalLlmGateway>();

        first.Should().BeOfType<ConCalLlmGateway>();
        second.Should().BeSameAs(first);
        provider.GetRequiredService<IGeminiContentTransport>().Should().BeOfType<GoogleGenAiContentTransport>();
        provider.GetRequiredService<IJitterSource>().Should().BeOfType<RandomJitterSource>();
        provider.GetRequiredService<TimeProvider>().Should().BeSameAs(TimeProvider.System);
        provider.GetRequiredService<LlmResilientExecutor>().Should().BeSameAs(provider.GetRequiredService<LlmResilientExecutor>());
        provider.GetRequiredService<RequestThrottler>().Should().BeSameAs(provider.GetRequiredService<RequestThrottler>());
    }

    [Fact]
    public void SeamAddConCalLlm_ComposesWithConfigurationAndGuard_ResolvingSingletons()
    {
        var services = ComposedServices();
        services.AddConCalLlm(() => RecordingHttpMessageHandler.Success());
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var first = provider.GetRequiredService<IConCalLlmGateway>();

        first.Should().BeOfType<ConCalLlmGateway>();
        provider.GetRequiredService<IConCalLlmGateway>().Should().BeSameAs(first);
        provider.GetRequiredService<IGeminiContentTransport>().Should().BeOfType<GoogleGenAiContentTransport>();
    }

    [Fact]
    public async Task PublicAddConCalLlm_EmptyBatch_NeverCallsGuard()
    {
        var guard = GatewayComposition.GuardReturning(GatewayComposition.SentinelKey);
        var services = ComposedServices(guard);
        services.AddConCalLlm();
        using var provider = services.BuildServiceProvider();
        var gateway = provider.GetRequiredService<IConCalLlmGateway>();

        var result = await gateway.DecomposeCreditsAsync([]);

        result.Items.Should().BeEmpty();
        result.RetryCount.Should().Be(0);
        guard.DidNotReceive().GetRequiredApiKey();
    }

    [Fact]
    public async Task PublicAddConCalLlm_MissingKey_PropagatesUnwrapped_WithoutNetwork()
    {
        var missing = new MissingGeminiApiKeyException();
        var guard = Substitute.For<IGeminiApiKeyGuard>();
        guard.GetRequiredApiKey().Returns(_ => throw missing);
        var services = ComposedServices(guard);
        services.AddConCalLlm();
        using var provider = services.BuildServiceProvider();
        var gateway = provider.GetRequiredService<IConCalLlmGateway>();

        var act = () => gateway.ExtractAlbumCuratorsAsync([new AlbumBatchItem(1, "Late Night Tales: Bonobo")]);

        (await act.Should().ThrowExactlyAsync<MissingGeminiApiKeyException>()).Which.Should().BeSameAs(missing);
        guard.Received(1).GetRequiredApiKey();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PreRegisteredTimeProvider_IsNotOverwritten(bool useSeam)
    {
        var clock = new ManualTimeProvider();
        var services = ComposedServices();
        services.AddSingleton<TimeProvider>(clock);

        _ = useSeam ? services.AddConCalLlm(() => RecordingHttpMessageHandler.Success()) : services.AddConCalLlm();
        using var provider = services.BuildServiceProvider();

        services.Where(d => d.ServiceType == typeof(TimeProvider)).Should().ContainSingle();
        provider.GetRequiredService<TimeProvider>().Should().BeSameAs(clock);
    }

    [Fact]
    public void PreRegisteredTransport_IsNotOverwritten_AndIsUsedByTheGateway()
    {
        var transport = new FakeContentTransport();
        var services = ComposedServices();
        services.AddSingleton<IGeminiContentTransport>(transport);

        services.AddConCalLlm();
        using var provider = services.BuildServiceProvider();

        services.Where(d => d.ServiceType == typeof(IGeminiContentTransport)).Should().ContainSingle();
        provider.GetRequiredService<IGeminiContentTransport>().Should().BeSameAs(transport);
    }

    [Fact]
    public async Task PreRegisteredTransport_ReceivesGatewayCalls()
    {
        var @case = GatewayCase.Get(GatewayCase.Credits);
        var transport = new FakeContentTransport().Respond(@case.ValidResponse);
        var services = ComposedServices();
        services.AddSingleton<TimeProvider>(new ManualTimeProvider());
        services.AddSingleton<IGeminiContentTransport>(transport);
        services.AddConCalLlm();
        using var provider = services.BuildServiceProvider();

        var outcome = await @case.Invoke(provider.GetRequiredService<IConCalLlmGateway>(), BatchKind.Valid, CancellationToken.None);

        outcome.Items.Should().HaveCount(2);
        transport.CallCount.Should().Be(1);
    }
}
