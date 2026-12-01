// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #59, Epic #4 Phase 3C FR-2.1 / FR-2.2) - EnvironmentalContextGateway.
//
//   * GetLocationAsync: GET https://geo.kamero.ai/api/geo; latitude/longitude as JSON number or
//     invariant-culture numeric string; optional city/country strings; GeoLocation.Create sanitizes
//   * GetCurrentWeatherAsync: ArgumentNullException on null; invariant-culture Open-Meteo URL;
//     current_weather.{temperature, windspeed, weathercode} → WeatherSnapshot.Create
//   * every failure (non-2xx, HttpRequestException, internal timeout, JsonException, unusable
//     payload, DomainException, any other exception such as an invalid charset) → null + warning;
//     caller cancellation propagates
//   * logs carry only the operation and status code / exception type — never bodies or coordinates
// ─────────────────────────────────────────────────────────────────────────────

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using Reco.Domain.LibraryIntegration;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class EnvironmentalContextGatewayTests
{
    private readonly FakeHttpMessageHandler _handler = new();
    private readonly CapturingLogger<EnvironmentalContextGateway> _logger = new();

    private static readonly GeoLocation Paris = GeoLocation.Create("Paris", "France", 48.8566, 2.3522);

    private EnvironmentalContextGateway CreateSut() => new(new HttpClient(_handler), _logger);

    /// <summary>A 200 whose Content-Type names an unknown charset: ReadFromJsonAsync throws InvalidOperationException.</summary>
    private void RespondWithInvalidCharset(string body) =>
        _handler.Enqueue((_, _) =>
        {
            var content = new StringContent(body);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "not-a-charset" };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        });

    private void ShouldHaveLoggedSingleWarning(string operation, string detail)
    {
        _logger.Entries.Should().ContainSingle();
        var (level, text) = _logger.Entries.Single();
        level.Should().Be(LogLevel.Warning);
        text.Should().Contain($"[EnvContext/{operation}]").And.Contain(detail);
    }

    private void LogsShouldNotLeak(params string[] secrets)
    {
        foreach (var secret in secrets)
        {
            _logger.AllText.Should().NotContain(secret);
        }
    }

    // ── GetLocationAsync: success ────────────────────────────────────────────

    [Fact]
    public async Task Location_NumericCoordinates_MapsToGeoLocation_UsingGeoUrl()
    {
        _handler.Respond(HttpStatusCode.OK, """{ "city": "Paris", "country": "France", "latitude": 48.8566, "longitude": 2.3522 }""");

        var location = await CreateSut().GetLocationAsync();

        location.Should().Be(GeoLocation.Create("Paris", "France", 48.8566, 2.3522));
        var request = _handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.Should().Be(new Uri("https://geo.kamero.ai/api/geo"));
        EnvironmentalContextGateway.GeoUrl.Should().Be("https://geo.kamero.ai/api/geo");
        _logger.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Location_StringCoordinates_AreParsedWithInvariantCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            _handler.Respond(HttpStatusCode.OK, """{ "city": "Paris", "country": "France", "latitude": "48.8566", "longitude": "-2.3522" }""");

            var location = await CreateSut().GetLocationAsync();

            location.Should().NotBeNull();
            location!.Latitude.Should().Be(48.8566);
            location.Longitude.Should().Be(-2.3522);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData("""{ "latitude": 1, "longitude": 2 }""", null, null)]
    [InlineData("""{ "city": 42, "country": true, "latitude": 1, "longitude": 2 }""", null, null)]
    [InlineData("""{ "city": null, "country": null, "latitude": 1, "longitude": 2 }""", null, null)]
    [InlineData("""{ "city": "   ", "country": "undefined", "latitude": 1, "longitude": 2 }""", null, null)]
    [InlineData("""{ "city": "UNDEFINED", "country": "", "latitude": 1, "longitude": 2 }""", null, null)]
    [InlineData("""{ "city": "  Lyon ", "latitude": 1, "longitude": 2 }""", "Lyon", null)]
    [InlineData("""{ "country": "France", "latitude": 1, "longitude": 2 }""", null, "France")]
    public async Task Location_CityAndCountry_AreOptionalAndSanitized(string json, string? city, string? country)
    {
        _handler.Respond(HttpStatusCode.OK, json);

        var location = await CreateSut().GetLocationAsync();

        location.Should().NotBeNull();
        location!.City.Should().Be(city);
        location.Country.Should().Be(country);
        location.Latitude.Should().Be(1);
        location.Longitude.Should().Be(2);
    }

    // ── GetLocationAsync: unusable payloads ──────────────────────────────────

    [Theory]
    [InlineData("null")]
    [InlineData("""[ { "latitude": 1, "longitude": 2 } ]""")]
    [InlineData("\"just a string\"")]
    [InlineData("""{ "city": "Paris" }""")]
    [InlineData("""{ "latitude": 48.85 }""")]
    [InlineData("""{ "longitude": 2.35 }""")]
    [InlineData("""{ "latitude": true, "longitude": 2.35 }""")]
    [InlineData("""{ "latitude": null, "longitude": 2.35 }""")]
    [InlineData("""{ "latitude": 48.85, "longitude": {} }""")]
    [InlineData("""{ "latitude": "north", "longitude": 2.35 }""")]
    [InlineData("""{ "latitude": "48,85", "longitude": 2.35 }""")]
    public async Task Location_UnusablePayload_ReturnsNull_AndWarns(string json)
    {
        _handler.Respond(HttpStatusCode.OK, json);

        var location = await CreateSut().GetLocationAsync();

        location.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Geo", "unusable");
    }

    [Theory]
    [InlineData("""{ "city": "Nowhere", "latitude": 91.5, "longitude": 2.35 }""")]
    [InlineData("""{ "city": "Nowhere", "latitude": 48.85, "longitude": -180.5 }""")]
    public async Task Location_DomainRejectedCoordinates_ReturnNull_WithoutLeakingCoordinates(string json)
    {
        _handler.Respond(HttpStatusCode.OK, json);

        var location = await CreateSut().GetLocationAsync();

        location.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Geo", "DomainException");
        LogsShouldNotLeak("91.5", "-180.5", "Nowhere", "between");
    }

    [Theory]
    [InlineData("""{ "city": "Nowhere", "latitude": "NaN", "longitude": 2.35 }""")]
    [InlineData("""{ "city": "Nowhere", "latitude": "Infinity", "longitude": 2.35 }""")]
    [InlineData("""{ "city": "Nowhere", "latitude": "1e400", "longitude": 2.35 }""")]
    [InlineData("""{ "city": "Nowhere", "latitude": 1e400, "longitude": 2.35 }""")]
    [InlineData("""{ "city": "Nowhere", "latitude": 48.85, "longitude": -1e400 }""")]
    public async Task Location_NonFiniteCoordinates_AreUnusable_ReturnNull_WithoutLeaking(string json)
    {
        _handler.Respond(HttpStatusCode.OK, json);

        var location = await CreateSut().GetLocationAsync();

        location.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Geo", "unusable");
        LogsShouldNotLeak("NaN", "∞", "Infinity", "1e400", "Nowhere");
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    public async Task Location_InvalidJson_ReturnsNull_AndWarns(string body)
    {
        _handler.Respond(HttpStatusCode.OK, body);

        var location = await CreateSut().GetLocationAsync();

        location.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Geo", "JsonException");
        LogsShouldNotLeak("not json");
    }

    // ── GetLocationAsync: transport failures ─────────────────────────────────

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    public async Task Location_NonSuccessStatus_ReturnsNull_AndLogsStatusOnly(HttpStatusCode status)
    {
        _handler.Respond(status, """{ "error": "secret-body-content", "latitude": 48.85, "longitude": 2.35 }""");

        var location = await CreateSut().GetLocationAsync();

        location.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Geo", $"HTTP {(int)status}");
        LogsShouldNotLeak("secret-body-content", "48.85");
    }

    [Fact]
    public async Task Location_HttpRequestException_ReturnsNull_WithoutLoggingExceptionMessage()
    {
        _handler.Throw(new HttpRequestException("connection refused at 48.8566,2.3522"));

        var location = await CreateSut().GetLocationAsync();

        location.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Geo", "HttpRequestException");
        LogsShouldNotLeak("connection refused", "48.8566");
    }

    [Fact]
    public async Task Location_InternalTimeout_ReturnsNull_AndWarns()
    {
        _handler.Throw(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout"));

        var location = await CreateSut().GetLocationAsync(CancellationToken.None);

        location.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Geo", "TaskCanceledException");
    }

    [Fact]
    public async Task Location_InvalidCharset_ReturnsNull_AndLogsExceptionTypeOnly()
    {
        RespondWithInvalidCharset("""{ "latitude": 48.85, "longitude": 2.35 }""");

        var location = await CreateSut().GetLocationAsync();

        location.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Geo", "InvalidOperationException");
        LogsShouldNotLeak("not-a-charset", "48.85");
    }

    [Fact]
    public async Task Location_UnexpectedException_ReturnsNull_WithoutLoggingExceptionMessage()
    {
        _handler.Throw(new InvalidOperationException("boom at 48.8566,2.3522"));

        var location = await CreateSut().GetLocationAsync();

        location.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Geo", "InvalidOperationException");
        LogsShouldNotLeak("boom", "48.8566");
    }

    [Fact]
    public async Task Location_RealHttpClientTimeout_ReturnsNull()
    {
        _handler.Hang();
        var sut = new EnvironmentalContextGateway(
            new HttpClient(_handler) { Timeout = TimeSpan.FromMilliseconds(50) }, _logger);

        var location = await sut.GetLocationAsync();

        location.Should().BeNull();
        _logger.Entries.Should().ContainSingle(e => e.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task Location_CallerCancelledBeforeRequest_Propagates()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _handler.Respond(HttpStatusCode.OK, """{ "latitude": 1, "longitude": 2 }""");

        var act = () => CreateSut().GetLocationAsync(cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _logger.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Location_CallerCancelledDuringRequest_Propagates()
    {
        using var cts = new CancellationTokenSource();
        _handler.Enqueue((_, ct) =>
        {
            cts.Cancel();
            ct.ThrowIfCancellationRequested();
            throw new InvalidOperationException("unreachable");
        });

        var act = () => CreateSut().GetLocationAsync(cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _logger.Entries.Should().BeEmpty();
    }

    // ── GetCurrentWeatherAsync: success ──────────────────────────────────────

    [Fact]
    public async Task Weather_NullLocation_Throws()
    {
        var act = () => CreateSut().GetCurrentWeatherAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).Which.ParamName.Should().Be("location");
        _handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Weather_RequestUri_UsesInvariantCulture_UnderFrenchCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            _handler.Respond(HttpStatusCode.OK, """{ "current_weather": { "temperature": 12.5, "windspeed": 7.2, "weathercode": 3 } }""");

            await CreateSut().GetCurrentWeatherAsync(GeoLocation.Create(null, null, 48.8566, -2.3522));

            var request = _handler.Requests.Single();
            request.Method.Should().Be(HttpMethod.Get);
            request.Uri.AbsoluteUri.Should().Be(
                "https://api.open-meteo.com/v1/forecast?latitude=48.8566&longitude=-2.3522&current_weather=true");
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public async Task Weather_ValidPayload_MapsToWeatherSnapshot()
    {
        _handler.Respond(HttpStatusCode.OK, """
            { "latitude": 48.86, "current_weather": { "temperature": -4.5, "windspeed": 18.25, "winddirection": 270, "weathercode": 61, "time": "2026-12-01T10:00" } }
            """);

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().NotBeNull();
        weather!.TemperatureCelsius.Should().Be(-4.5);
        weather.WindspeedKmh.Should().Be(18.25);
        weather.WeatherCode.Should().Be(61);
        weather.Should().Be(WeatherSnapshot.Create(-4.5, 18.25, 61));
        _logger.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Weather_IntegralNumbers_AndZeroWind_AreAccepted()
    {
        _handler.Respond(HttpStatusCode.OK, """{ "current_weather": { "temperature": 20, "windspeed": 0, "weathercode": 0 } }""");

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().Be(WeatherSnapshot.Create(20, 0, 0));
    }

    // ── GetCurrentWeatherAsync: unusable payloads ────────────────────────────

    [Theory]
    [InlineData("null")]
    [InlineData("""[ { "current_weather": { "temperature": 1, "windspeed": 2, "weathercode": 3 } } ]""")]
    [InlineData("{}")]
    [InlineData("""{ "current_weather": null }""")]
    [InlineData("""{ "current_weather": [ 1, 2, 3 ] }""")]
    [InlineData("""{ "current_weather": "sunny" }""")]
    [InlineData("""{ "current_weather": { "windspeed": 2, "weathercode": 3 } }""")]
    [InlineData("""{ "current_weather": { "temperature": null, "windspeed": 2, "weathercode": 3 } }""")]
    [InlineData("""{ "current_weather": { "temperature": "12.5", "windspeed": 2, "weathercode": 3 } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "weathercode": 3 } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "windspeed": null, "weathercode": 3 } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "windspeed": "calm", "weathercode": 3 } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "windspeed": 2 } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "windspeed": 2, "weathercode": null } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "windspeed": 2, "weathercode": "3" } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "windspeed": 2, "weathercode": 3.5 } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "windspeed": 2, "weathercode": 3000000000 } }""")]
    public async Task Weather_UnusablePayload_ReturnsNull_AndWarns(string json)
    {
        _handler.Respond(HttpStatusCode.OK, json);

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Weather", "unusable");
    }

    /// <remarks>
    /// On .NET 10 <c>JsonElement.TryGetDouble</c> maps an overflowing literal to ±Infinity (returns true);
    /// the gateway treats non-finite values as unparsable, so these degrade to an unusable payload.
    /// </remarks>
    [Theory]
    [InlineData("""{ "current_weather": { "temperature": 1e400, "windspeed": 2, "weathercode": 3 } }""")]
    [InlineData("""{ "current_weather": { "temperature": -1e400, "windspeed": 2, "weathercode": 3 } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "windspeed": 1e400, "weathercode": 3 } }""")]
    [InlineData("""{ "current_weather": { "temperature": 1, "windspeed": -1e400, "weathercode": 3 } }""")]
    public async Task Weather_OverflowingNumbers_AreUnusable_ReturnNull(string json)
    {
        _handler.Respond(HttpStatusCode.OK, json);

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Weather", "unusable");
    }

    [Fact]
    public async Task Weather_InvalidCharset_ReturnsNull_AndLogsExceptionTypeOnly()
    {
        RespondWithInvalidCharset("""{ "current_weather": { "temperature": 1, "windspeed": 2, "weathercode": 3 } }""");

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Weather", "InvalidOperationException");
        LogsShouldNotLeak("not-a-charset");
    }

    [Fact]
    public async Task Weather_UnexpectedException_ReturnsNull_WithoutLoggingExceptionMessage()
    {
        _handler.Throw(new InvalidOperationException("boom"));

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Weather", "InvalidOperationException");
        LogsShouldNotLeak("boom");
    }

    [Fact]
    public async Task Weather_NegativeWindspeed_DomainException_ReturnsNull_WithoutLeakingValue()
    {
        _handler.Respond(HttpStatusCode.OK, """{ "current_weather": { "temperature": 10, "windspeed": -3.75, "weathercode": 1 } }""");

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Weather", "DomainException");
        LogsShouldNotLeak("-3.75", "non-negative");
    }

    [Fact]
    public async Task Weather_InvalidJson_ReturnsNull_AndWarns()
    {
        _handler.Respond(HttpStatusCode.OK, "<html>oops</html>");

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Weather", "JsonException");
        LogsShouldNotLeak("oops");
    }

    // ── GetCurrentWeatherAsync: transport failures ───────────────────────────

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Weather_NonSuccessStatus_ReturnsNull_AndLogsStatusOnly(HttpStatusCode status)
    {
        _handler.Respond(status, """{ "reason": "secret-weather-body" }""");

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Weather", $"HTTP {(int)status}");
        LogsShouldNotLeak("secret-weather-body", "48.8566", "2.3522");
    }

    [Fact]
    public async Task Weather_HttpRequestException_ReturnsNull_WithoutLeakingCoordinates()
    {
        _handler.Throw(new HttpRequestException(
            "failed https://api.open-meteo.com/v1/forecast?latitude=48.8566&longitude=2.3522"));

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris);

        weather.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Weather", "HttpRequestException");
        LogsShouldNotLeak("48.8566", "2.3522", "open-meteo");
    }

    [Fact]
    public async Task Weather_InternalTimeout_ReturnsNull_AndWarns()
    {
        _handler.Throw(new TaskCanceledException("timeout"));

        var weather = await CreateSut().GetCurrentWeatherAsync(Paris, CancellationToken.None);

        weather.Should().BeNull();
        ShouldHaveLoggedSingleWarning("Weather", "TaskCanceledException");
    }

    [Fact]
    public async Task Weather_CallerCancelledBeforeRequest_Propagates()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _handler.Respond(HttpStatusCode.OK, """{ "current_weather": { "temperature": 1, "windspeed": 2, "weathercode": 3 } }""");

        var act = () => CreateSut().GetCurrentWeatherAsync(Paris, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _logger.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Weather_CallerCancelledDuringRequest_Propagates()
    {
        using var cts = new CancellationTokenSource();
        _handler.Enqueue((_, ct) =>
        {
            cts.Cancel();
            ct.ThrowIfCancellationRequested();
            throw new InvalidOperationException("unreachable");
        });

        var act = () => CreateSut().GetCurrentWeatherAsync(Paris, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        _logger.Entries.Should().BeEmpty();
    }
}
