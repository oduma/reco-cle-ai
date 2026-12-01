// HTTP contract tests for GET /api/environment/context (Epic #4 Phase 3C, FR-3 / AC-6). The environmental
// context gateway is a substitute, so no test ever reaches geo.kamero.ai or Open-Meteo; the host uses a
// temp REASONIC_DB_PATH, so the tracked src/server/Reco.Api/reasonic.db is never touched.

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Domain.LibraryIntegration;

namespace Reco.Api.Tests.Controllers;

public sealed class EnvironmentHttpTests : HttpTestBase
{
    private const string Url = "/api/environment/context";

    [Fact]
    public async Task Gateway_ResolvesFromTheHostContainer_AsTheStub()
    {
        await using var scope = Factory.Services.CreateAsyncScope();

        scope.ServiceProvider.GetRequiredService<IEnvironmentalContextGateway>()
            .Should().BeSameAs(Factory.EnvironmentalContext);
    }

    [Fact]
    public void Host_UsesATempDatabasePath()
    {
        Factory.DbPath.Should().StartWith(Path.GetTempPath());
        Path.GetFileName(Factory.DbPath).Should().NotBe("reasonic.db");
    }

    [Fact]
    public async Task GetContext_PopulatedStub_Returns200WithTheExactCamelCaseBody()
    {
        var location = GeoLocation.Create("Paris", "France", 48.85, 2.35);
        Factory.EnvironmentalContext.GetLocationAsync(default).ReturnsForAnyArgs(location);
        Factory.EnvironmentalContext.GetCurrentWeatherAsync(default!, default)
            .ReturnsForAnyArgs(WeatherSnapshot.Create(12.0, 20.0, 61));

        var response = await Client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal("locationLabel", "locationContext", "weatherContext");
        json.GetProperty("locationLabel").GetString().Should().Be("Paris, France");
        json.GetProperty("locationContext").GetString().Should().Be("The user is located in Paris, France.");
        json.GetProperty("weatherContext").GetString()
            .Should().Be("Outside it is raining, there is a light wind and as temperature is Normal");
        await Factory.EnvironmentalContext.Received(1).GetCurrentWeatherAsync(location, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetContext_DegradedStub_Returns200WithAllMembersNull()
    {
        var response = await Client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal("locationLabel", "locationContext", "weatherContext");
        json.EnumerateObject().Should().OnlyContain(p => p.Value.ValueKind == JsonValueKind.Null);
        await Factory.EnvironmentalContext.DidNotReceiveWithAnyArgs().GetCurrentWeatherAsync(default!, default);
    }
}
