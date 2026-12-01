// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #43, Epic #2 FR-5.4) - LegacyOllamaGatewayAdapter.
//
//   Implements Reco.Application IOllamaGateway on top of the legacy IOllamaGatewayService until
//   Phase 3B (#3) registers the real Infrastructure gateway:
//   * GenerateDiaryEntryAsync passes prompt, model (whisper/shout or null) and token through
//   * GetRecommendationAsync throws NotSupportedException
//   * Program.cs registers it with TryAddScoped after AddInfrastructure, so an existing
//     IOllamaGateway registration always wins.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reco.Api.Services;
using Reco.Application.LibraryIntegration.Abstractions;

namespace Reco.Api.Tests.Services;

public sealed class LegacyOllamaGatewayAdapterTests
{
    private readonly IOllamaGatewayService _legacy = Substitute.For<IOllamaGatewayService>();
    private readonly LegacyOllamaGatewayAdapter _sut;

    public LegacyOllamaGatewayAdapterTests() => _sut = new LegacyOllamaGatewayAdapter(_legacy);

    [Theory]
    [InlineData(null)]
    [InlineData("llama3.1:8b")]
    [InlineData("gemma4:e4b")]
    public async Task GenerateDiaryEntryAsync_DelegatesPromptModelAndToken(string? model)
    {
        using var cts = new CancellationTokenSource();
        _legacy.GenerateDiaryEntryAsync("day prompt", model, cts.Token).Returns("Dear diary");

        var result = await _sut.GenerateDiaryEntryAsync("day prompt", model, cts.Token);

        result.Should().Be("Dear diary");
        await _legacy.Received(1).GenerateDiaryEntryAsync("day prompt", model, cts.Token);
    }

    [Fact]
    public async Task GetRecommendationAsync_ThrowsNotSupported()
    {
        var act = () => _sut.GetRecommendationAsync("prompt", [], "system", "llama3.1:8b");

        await act.Should().ThrowAsync<NotSupportedException>();
        _legacy.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public void TryAddScoped_DoesNotOverrideAPreRegisteredGateway()
    {
        var existing = Substitute.For<IOllamaGateway>();
        var services = new ServiceCollection();
        services.AddScoped(_ => existing);

        services.TryAddScoped<IOllamaGateway, LegacyOllamaGatewayAdapter>();

        services.Should().ContainSingle(d => d.ServiceType == typeof(IOllamaGateway))
            .Which.ImplementationType.Should().BeNull();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IOllamaGateway>().Should().BeSameAs(existing);
    }

    [Fact]
    public void TryAddScoped_RegistersAdapter_WhenNoGatewayExists()
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => _legacy);

        services.TryAddScoped<IOllamaGateway, LegacyOllamaGatewayAdapter>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IOllamaGateway>().Should().BeOfType<LegacyOllamaGatewayAdapter>();
    }
}
