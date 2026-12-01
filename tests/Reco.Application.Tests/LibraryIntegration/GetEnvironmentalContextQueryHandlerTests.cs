// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #58, Epic #4 - Phase 3C):
//   sealed record GetEnvironmentalContextQuery : IQuery<EnvironmentalContextResult>
//   sealed record EnvironmentalContextResult(string? LocationLabel, string? LocationContext, string? WeatherContext)
//   GetEnvironmentalContextQueryHandler(IEnvironmentalContextGateway):
//     - location null      -> (null, null, null); weather is never requested.
//     - location present   -> (DisplayLabel, PromptContext, weather?.ToPromptContext()).
//     - OperationCanceledException from either gateway call propagates; the caller token is forwarded.
// -----------------------------------------------------------------------------
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.LibraryIntegration.Queries;
using Reco.Domain.LibraryIntegration;

namespace Reco.Application.Tests.LibraryIntegration;

public class GetEnvironmentalContextQueryHandlerTests
{
    private readonly IEnvironmentalContextGateway _gateway = Substitute.For<IEnvironmentalContextGateway>();

    private GetEnvironmentalContextQueryHandler CreateSut() => new(_gateway);

    [Fact]
    public async Task LocationAndWeather_PopulatesAllFieldsWithPhase16Wording()
    {
        var location = GeoLocation.Create("Paris", "France", 48.85, 2.35);
        var weather = WeatherSnapshot.Create(18, 10, 0);
        _gateway.GetLocationAsync(Arg.Any<CancellationToken>()).Returns(location);
        _gateway.GetCurrentWeatherAsync(location, Arg.Any<CancellationToken>()).Returns(weather);

        var result = await CreateSut().Handle(new GetEnvironmentalContextQuery(), CancellationToken.None);

        result.Should().Be(new EnvironmentalContextResult(
            "Paris, France",
            "The user is located in Paris, France.",
            "Outside it is a clear sky, there is no wind and as temperature is Nice"));
    }

    [Fact]
    public async Task LocationWithNullWeather_SetsLocationFieldsAndNullWeather()
    {
        var location = GeoLocation.Create("Berlin", "Germany", 52.52, 13.40);
        _gateway.GetLocationAsync(Arg.Any<CancellationToken>()).Returns(location);
        _gateway.GetCurrentWeatherAsync(location, Arg.Any<CancellationToken>()).Returns((WeatherSnapshot?)null);

        var result = await CreateSut().Handle(new GetEnvironmentalContextQuery(), CancellationToken.None);

        result.LocationLabel.Should().Be("Berlin, Germany");
        result.LocationContext.Should().Be("The user is located in Berlin, Germany.");
        result.WeatherContext.Should().BeNull();
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("   ", "undefined")]
    [InlineData("undefined", "UNDEFINED")]
    [InlineData(null, null)]
    public async Task LocationWithoutLabel_AndWeather_OnlyWeatherContextIsSet(string? city, string? country)
    {
        var location = GeoLocation.Create(city, country, 10, 20);
        var weather = WeatherSnapshot.Create(-5, 60, 63);
        _gateway.GetLocationAsync(Arg.Any<CancellationToken>()).Returns(location);
        _gateway.GetCurrentWeatherAsync(location, Arg.Any<CancellationToken>()).Returns(weather);

        var result = await CreateSut().Handle(new GetEnvironmentalContextQuery(), CancellationToken.None);

        result.LocationLabel.Should().BeNull();
        result.LocationContext.Should().BeNull();
        result.WeatherContext.Should().Be("Outside it is raining, there is a strong wind and as temperature is Very Cold");
    }

    [Fact]
    public async Task NullLocation_ReturnsAllNull_AndNeverRequestsWeather()
    {
        _gateway.GetLocationAsync(Arg.Any<CancellationToken>()).Returns((GeoLocation?)null);

        var result = await CreateSut().Handle(new GetEnvironmentalContextQuery(), CancellationToken.None);

        result.Should().Be(new EnvironmentalContextResult(null, null, null));
        await _gateway.DidNotReceive().GetCurrentWeatherAsync(Arg.Any<GeoLocation>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CallerToken_IsForwardedToBothGatewayCalls()
    {
        using var cts = new CancellationTokenSource();
        var location = GeoLocation.Create("Oslo", "Norway", 59.91, 10.75);
        _gateway.GetLocationAsync(cts.Token).Returns(location);
        _gateway.GetCurrentWeatherAsync(location, cts.Token).Returns(WeatherSnapshot.Create(12, 20, 3));

        await CreateSut().Handle(new GetEnvironmentalContextQuery(), cts.Token);

        await _gateway.Received(1).GetLocationAsync(cts.Token);
        await _gateway.Received(1).GetCurrentWeatherAsync(location, cts.Token);
    }

    [Fact]
    public async Task CancellationFromGetLocation_Propagates_AndWeatherIsNotRequested()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _gateway.GetLocationAsync(cts.Token).Returns(Task.FromCanceled<GeoLocation?>(cts.Token));

        var act = () => CreateSut().Handle(new GetEnvironmentalContextQuery(), cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        await _gateway.DidNotReceive().GetCurrentWeatherAsync(Arg.Any<GeoLocation>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CancellationFromGetCurrentWeather_Propagates()
    {
        using var cts = new CancellationTokenSource();
        var location = GeoLocation.Create("Rome", "Italy", 41.90, 12.50);
        _gateway.GetLocationAsync(cts.Token).Returns(location);
        _gateway.GetCurrentWeatherAsync(location, cts.Token)
            .Returns(Task.FromException<WeatherSnapshot?>(new OperationCanceledException(cts.Token)));

        var act = () => CreateSut().Handle(new GetEnvironmentalContextQuery(), cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        await _gateway.Received(1).GetCurrentWeatherAsync(location, cts.Token);
    }
}
