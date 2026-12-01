using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Reco.Api.Tests.Controllers;

/// <summary>
/// One fresh host (and temp database) per test, so the mutating HTTP scenarios never share state.
/// </summary>
public abstract class HttpTestBase : IAsyncLifetime
{
    protected ReasonicApiFactory Factory { get; } = new();

    protected HttpClient Client { get; private set; } = null!;

    public Task InitializeAsync()
    {
        Client = Factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
    }

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    /// <summary>Asserts the legacy <c>{ "error": "..." }</c> payload and returns the message.</summary>
    protected static async Task<string> ShouldBeErrorAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        response.StatusCode.Should().Be(status);
        var json = await ReadJsonAsync(response);
        json.ValueKind.Should().Be(JsonValueKind.Object);
        json.EnumerateObject().Select(p => p.Name).Should().Equal("error");
        var message = json.GetProperty("error").GetString();
        message.Should().NotBeNullOrWhiteSpace();
        return message!;
    }

    /// <summary>Asserts the [ApiController] automatic model-validation 400 for <paramref name="field"/>.</summary>
    protected static async Task ShouldBeValidationProblemAsync(HttpResponseMessage response, string field)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var json = await ReadJsonAsync(response);
        json.GetProperty("errors").TryGetProperty(field, out _).Should().BeTrue();
    }

    protected static string[] PropertyNames(JsonElement element) =>
        [.. element.EnumerateObject().Select(p => p.Name)];

    protected Task<HttpResponseMessage> PutJsonAsync<T>(string url, T body) => Client.PutAsJsonAsync(url, body);

    protected Task<HttpResponseMessage> PostJsonAsync<T>(string url, T body) => Client.PostAsJsonAsync(url, body);
}
