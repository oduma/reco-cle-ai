// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #43, Epic #2 FR-5.4) - LegacyGeminiGatewayAdapter.
//
//   Implements Reco.Application IGeminiGateway on top of the legacy IGeminiGatewayService until
//   Phase 3B (#3) registers the real Infrastructure gateway:
//   * GenerateDiaryEntryAsync passes prompt, model and token straight through
//   * GetRecommendationAsync throws NotSupportedException
//   * Program.cs registers it with TryAddScoped after AddInfrastructure, so an existing
//     IGeminiGateway registration always wins.
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reco.Api.Services;
using Reco.Application.LibraryIntegration.Abstractions;

namespace Reco.Api.Tests.Services;

public sealed class LegacyGeminiGatewayAdapterTests
{
    private readonly IGeminiGatewayService _legacy = Substitute.For<IGeminiGatewayService>();
    private readonly LegacyGeminiGatewayAdapter _sut;

    public LegacyGeminiGatewayAdapterTests() => _sut = new LegacyGeminiGatewayAdapter(_legacy);

    [Theory]
    [InlineData(null)]
    [InlineData("gemini-2.5-flash")]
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
        var act = () => _sut.GetRecommendationAsync("prompt", []);

        await act.Should().ThrowAsync<NotSupportedException>();
        _legacy.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public void TryAddScoped_DoesNotOverrideAPreRegisteredGateway()
    {
        var existing = Substitute.For<IGeminiGateway>();
        var services = new ServiceCollection();
        services.AddScoped(_ => existing);

        services.TryAddScoped<IGeminiGateway, LegacyGeminiGatewayAdapter>();

        services.Should().ContainSingle(d => d.ServiceType == typeof(IGeminiGateway))
            .Which.ImplementationType.Should().BeNull();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IGeminiGateway>().Should().BeSameAs(existing);
    }

    [Fact]
    public void TryAddScoped_RegistersAdapter_WhenNoGatewayExists()
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => _legacy);

        services.TryAddScoped<IGeminiGateway, LegacyGeminiGatewayAdapter>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IGeminiGateway>().Should().BeOfType<LegacyGeminiGatewayAdapter>();
    }
}
