// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issues #52 and #53, Epic #3 FR-4 / FR-5):
//
//   #53: Singletons LastFmArtCache, ClementineInventoryCache, IProcessLauncher → SystemProcessLauncher;
//   typed HttpClient ILastFmGateway → LastFmGateway; Scoped IClementineLibraryGateway,
//   IClementineLauncherGateway and (TryAdd) TrackEnricher. No Singleton captures a Scoped service, and
//   every Phase 3B port resolves inside a scope under ValidateScopes + ValidateOnBuild.
//
//   AddLibraryIntegrationInfrastructure registers the typed HttpClients
//     IGeminiGateway → GeminiGateway (default HttpClient timeout)
//     IOllamaGateway → OllamaGateway (HttpClient.Timeout = 5 minutes, for slow local CPU inference)
//   Both resolve inside a request scope (they capture the scoped IAppSettingsReader) under
//   ValidateOnBuild + ValidateScopes, and a pre-registered IAppSettingsReader is not overridden.
//   Security: with the real IHttpClientFactory logging pipeline, no log line contains the Gemini key.
// ─────────────────────────────────────────────────────────────────────────────

using System.Net;
using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.Recommendations;
using Reco.Application.Recommendations.Abstractions;
using Reco.Application.SessionHistory;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class LibraryIntegrationServiceCollectionExtensionsTests
{
    private static IConfiguration Configuration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["REASONIC_DB_PATH"] = Path.Combine(Path.GetTempPath(), $"reco-llm-di-{Guid.NewGuid():N}.db"),
        }).Build();

    private static ServiceProvider BuildProvider(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

    private static HttpClient ClientOf(object gateway) =>
        (HttpClient)gateway.GetType()
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Single(f => f.FieldType == typeof(HttpClient))
            .GetValue(gateway)!;

    [Fact]
    public void Hook_ReturnsTheSameCollection_AndRegistersBothTypedClientsAsTransient()
    {
        var services = new ServiceCollection();

        var result = services.AddLibraryIntegrationInfrastructure(Configuration());

        result.Should().BeSameAs(services);
        services.Should().ContainSingle(d => d.ServiceType == typeof(IGeminiGateway))
            .Which.Lifetime.Should().Be(ServiceLifetime.Transient);
        services.Should().ContainSingle(d => d.ServiceType == typeof(IOllamaGateway))
            .Which.Lifetime.Should().Be(ServiceLifetime.Transient);
        services.Should().Contain(d => d.ServiceType == typeof(IHttpClientFactory));
        services.Should().NotContain(d => d.ServiceType == typeof(IAppSettingsReader), "Phase 3A registers the real reader");
    }

    [Fact]
    public void AddInfrastructure_ResolvesBothGatewaysInAScope_UnderStrictValidation()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(Configuration()));
        using var scope = provider.CreateScope();

        var gemini = scope.ServiceProvider.GetRequiredService<IGeminiGateway>();
        var ollama = scope.ServiceProvider.GetRequiredService<IOllamaGateway>();

        gemini.Should().BeOfType<GeminiGateway>();
        ollama.Should().BeOfType<OllamaGateway>();
        ClientOf(ollama).Timeout.Should().Be(TimeSpan.FromMinutes(5));
        ClientOf(gemini).Timeout.Should().Be(TimeSpan.FromSeconds(100), "Gemini keeps the HttpClient default, as before");
    }

    [Fact]
    public void Hook_RegistersTheLastFmAndClementineAdapters_WithTheirLifetimes()
    {
        var services = new ServiceCollection();

        services.AddLibraryIntegrationInfrastructure(Configuration());

        void ShouldRegister(Type service, ServiceLifetime lifetime, Type? implementation = null)
        {
            var descriptor = services.Should().ContainSingle(d => d.ServiceType == service).Which;
            descriptor.Lifetime.Should().Be(lifetime, service.Name);
            if (implementation is not null)
            {
                descriptor.ImplementationType.Should().Be(implementation);
            }
        }

        ShouldRegister(typeof(LastFmArtCache), ServiceLifetime.Singleton, typeof(LastFmArtCache));
        ShouldRegister(typeof(ClementineInventoryCache), ServiceLifetime.Singleton, typeof(ClementineInventoryCache));
        ShouldRegister(typeof(IProcessLauncher), ServiceLifetime.Singleton, typeof(SystemProcessLauncher));
        ShouldRegister(typeof(ILastFmGateway), ServiceLifetime.Transient);
        ShouldRegister(typeof(IClementineLibraryGateway), ServiceLifetime.Scoped, typeof(ClementineLibraryGateway));
        ShouldRegister(typeof(IClementineLauncherGateway), ServiceLifetime.Scoped, typeof(ClementineLauncherGateway));
        ShouldRegister(typeof(TrackEnricher), ServiceLifetime.Scoped, typeof(TrackEnricher));
    }

    [Fact]
    public void PreRegisteredTrackEnricher_IsNotDuplicated()
    {
        var services = new ServiceCollection();
        services.AddTransient<TrackEnricher>();

        services.AddLibraryIntegrationInfrastructure(Configuration());

        services.Should().ContainSingle(d => d.ServiceType == typeof(TrackEnricher))
            .Which.Lifetime.Should().Be(ServiceLifetime.Transient);
    }

    [Fact]
    public void AddInfrastructure_ResolvesEveryPhase3BPortInAScope_UnderStrictValidation()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(Configuration()));
        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();
        var sp = scopeA.ServiceProvider;

        sp.GetRequiredService<ILastFmGateway>().Should().BeOfType<LastFmGateway>();
        sp.GetRequiredService<IClementineLibraryGateway>().Should().BeOfType<ClementineLibraryGateway>();
        sp.GetRequiredService<IClementineLauncherGateway>().Should().BeOfType<ClementineLauncherGateway>();
        sp.GetRequiredService<IRecommendationHistoryRepository>().Should().NotBeNull();
        sp.GetRequiredService<ISuggestionCache>().Should().NotBeNull();
        sp.GetRequiredService<ISessionHistoryRepository>().Should().NotBeNull();
        sp.GetRequiredService<TrackEnricher>().Should().NotBeNull();
        sp.GetRequiredService<SessionContextAssembler>().Should().NotBeNull();

        sp.GetRequiredService<IClementineLibraryGateway>().Should().BeSameAs(sp.GetRequiredService<IClementineLibraryGateway>());
        sp.GetRequiredService<IClementineLibraryGateway>()
            .Should().NotBeSameAs(scopeB.ServiceProvider.GetRequiredService<IClementineLibraryGateway>());
        sp.GetRequiredService<LastFmArtCache>().Should().BeSameAs(scopeB.ServiceProvider.GetRequiredService<LastFmArtCache>());
        sp.GetRequiredService<ClementineInventoryCache>()
            .Should().BeSameAs(scopeB.ServiceProvider.GetRequiredService<ClementineInventoryCache>());
        sp.GetRequiredService<IProcessLauncher>().Should().BeOfType<SystemProcessLauncher>()
            .And.BeSameAs(scopeB.ServiceProvider.GetRequiredService<IProcessLauncher>());
    }

    [Fact]
    public void ScopedPorts_CannotBeResolvedFromTheRootProvider()
    {
        using var provider = BuildProvider(new ServiceCollection().AddInfrastructure(Configuration()));

        var act = () => provider.GetRequiredService<IClementineLibraryGateway>();

        act.Should().Throw<InvalidOperationException>().WithMessage("*scoped*");
    }

    [Fact]
    public void PreRegisteredSettingsReader_IsNotOverridden()
    {
        var reader = new FakeSettingsReader();
        var services = new ServiceCollection();
        services.AddScoped<IAppSettingsReader>(_ => reader);

        services.AddLibraryIntegrationInfrastructure(Configuration());

        using var provider = BuildProvider(services.AddLogging());
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IAppSettingsReader>().Should().BeSameAs(reader);
        scope.ServiceProvider.GetRequiredService<IGeminiGateway>().Should().BeOfType<GeminiGateway>();
    }

    [Fact]
    public async Task RealHttpClientFactoryPipeline_NeverLogsTheGeminiKey()
    {
        const string secret = "AIzaFactoryPipelineSecret-987654321";
        var capture = new CapturingLoggerProvider();
        var handler = new FakeHttpMessageHandler().Respond(
            HttpStatusCode.OK,
            JsonSerializer.Serialize(new { candidates = new[] { new { content = new { parts = new[] { new { text = "diary" } } } } } }));

        var services = new ServiceCollection().AddInfrastructure(Configuration());
        services.AddLogging(b => b.AddProvider(capture).SetMinimumLevel(LogLevel.Trace));
        services.AddScoped<IAppSettingsReader>(_ => new FakeSettingsReader()
            .Set(AppSettingKeys.GeminiApiKey, secret)
            .Set(AppSettingKeys.GeminiBaseUrl, "https://gemini.example.test"));
        services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => handler));

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var text = await scope.ServiceProvider.GetRequiredService<IGeminiGateway>().GenerateDiaryEntryAsync("p");

        text.Should().Be("diary");
        handler.Requests.Single().Uri.Query.Should().Be($"?key={secret}");
        capture.Lines.Should().Contain(l => l.Contains("System.Net.Http.HttpClient"), "the factory's own logging ran");
        string.Join('\n', capture.Lines).Should().NotContain(secret);
    }

    [Fact]
    public async Task RealHttpClientFactoryPipeline_NeverLogsTheLastFmKey()
    {
        const string secret = "lastfm-factory-pipeline-secret-42";
        var capture = new CapturingLoggerProvider();
        var handler = new FakeHttpMessageHandler().Respond(
            HttpStatusCode.OK, """{ "track": { "album": { "image": [ { "size": "large", "#text": "https://img/l.jpg" } ] } } }""");

        var services = new ServiceCollection().AddInfrastructure(Configuration());
        services.AddLogging(b => b.AddProvider(capture).SetMinimumLevel(LogLevel.Trace));
        services.AddScoped<IAppSettingsReader>(_ => new FakeSettingsReader()
            .Set(AppSettingKeys.LastFmApiKey, secret)
            .Set(AppSettingKeys.LastFmBaseUrl, "https://lastfm.example.test/2.0/"));
        services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => handler));

        using var provider = BuildProvider(services);
        using var scope = provider.CreateScope();
        var art = await scope.ServiceProvider.GetRequiredService<ILastFmGateway>()
            .GetAlbumArtUrlAsync(Reco.Domain.Recommendations.TrackIdentity.Create("T", "A"));

        art.Should().Be("https://img/l.jpg");
        handler.Requests.Single().Uri.Query.Should().Contain($"api_key={secret}");
        capture.Lines.Should().Contain(l => l.Contains("System.Net.Http.HttpClient"), "the factory's own logging ran");
        string.Join('\n', capture.Lines).Should().NotContain(secret);
    }
}
