// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #52, Epic #3 FR-4.2):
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
}
