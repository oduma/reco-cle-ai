using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Domain.Recommendations;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Shared transport for the LLM gateways (Epic #3 FR-4.2), ported from the legacy
/// <c>Reco.Api.Services.LlmGatewayBase</c>: the HTTP 429 retry loop, translation of transport and HTTP
/// failures into <see cref="LlmProviderException"/>, and <c>{narrative, tracks}</c> JSON parsing.
/// </summary>
internal abstract class LlmGatewayBase
{
    /// <summary>The number of retries after an HTTP 429 (so at most <c>MaxRetries + 1</c> requests).</summary>
    internal const int MaxRetries = 3;

    /// <summary>Retry delays used when a 429 response carries no usable <c>retryDelay</c>.</summary>
    internal static readonly IReadOnlyList<TimeSpan> FallbackRetryDelays =
        [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30)];

    /// <summary>Web defaults (as <c>PostAsJsonAsync</c>) plus omission of null members such as an absent system instruction.</summary>
    protected static readonly JsonSerializerOptions RequestJsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private const string Redaction = "***";

    protected LlmGatewayBase(string providerName, ILogger logger)
    {
        ProviderName = providerName;
        Logger = logger;
    }

    /// <summary>Gets the provider name reported by <see cref="LlmProviderException.ProviderName"/>.</summary>
    internal string ProviderName { get; }

    /// <summary>Gets or sets the wait between 429 retries; replaceable so tests run instantly.</summary>
    internal Func<TimeSpan, CancellationToken, Task> Delay { get; set; } = Task.Delay;

    protected ILogger Logger { get; }

    /// <summary>
    /// Sends the request, retrying HTTP 429 responses, and parses a successful response.
    /// </summary>
    /// <param name="sendRequest">Sends one attempt.</param>
    /// <param name="parseResponse">Parses a 2xx response.</param>
    /// <param name="operationName">The log prefix, e.g. <c>Gemini/Reco</c>.</param>
    /// <param name="redactedSecret">A credential replaced by <c>***</c> in logged error bodies, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">The caller's token; its cancellation propagates unchanged.</param>
    /// <exception cref="LlmProviderException">The provider failed, timed out, or kept rate-limiting.</exception>
    protected async Task<T> ExecuteWithRetryAsync<T>(
        Func<CancellationToken, Task<HttpResponseMessage>> sendRequest,
        Func<HttpResponseMessage, CancellationToken, Task<T>> parseResponse,
        string operationName,
        string? redactedSecret,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            var response = await SendAsync(sendRequest, cancellationToken);
            TimeSpan delay;
            try
            {
                if (response.IsSuccessStatusCode)
                {
                    return await parseResponse(response, cancellationToken);
                }

                var status = (int)response.StatusCode;
                var errorBody = Redact(await response.Content.ReadAsStringAsync(cancellationToken), redactedSecret);
                Logger.LogWarning("[{Op}] HTTP {Status} error response body: {Body}", operationName, status, errorBody);

                if (response.StatusCode != HttpStatusCode.TooManyRequests)
                {
                    throw new LlmProviderException(ProviderName, $"{ProviderName} returned HTTP {status}.", status);
                }

                if (attempt == MaxRetries)
                {
                    throw new LlmProviderException(
                        ProviderName, $"{ProviderName} rate limit exceeded after {MaxRetries} retries.", status);
                }

                delay = ParseRetryDelay(errorBody) ?? FallbackRetryDelays[attempt];
                Logger.LogWarning(
                    "[{Op}] Rate limit hit, retrying in {Delay}s (attempt {N}/{Max})",
                    operationName, delay.TotalSeconds, attempt + 1, MaxRetries);
            }
            finally
            {
                response.Dispose();
            }

            await Delay(delay, cancellationToken);
        }
    }

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);

    /// <summary>
    /// Parses the model's <c>{narrative, tracks}</c> JSON. Tracks with a blank title or artist are dropped;
    /// unparsable or wrongly shaped JSON degrades to an empty result (legacy behaviour).
    /// </summary>
    protected LlmRecommendationResult ParseRecommendation(string rawJson)
    {
        try
        {
            using var document = JsonDocument.Parse(rawJson);
            var root = document.RootElement;

            var narrative = root.TryGetProperty("narrative", out var n) ? n.GetString() ?? string.Empty : string.Empty;

            var tracks = new List<TrackIdentity>();
            if (root.TryGetProperty("tracks", out var tracksElement) && tracksElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var track in tracksElement.EnumerateArray())
                {
                    var title = track.TryGetProperty("title", out var t) ? t.GetString() : null;
                    var artist = track.TryGetProperty("artist", out var a) ? a.GetString() : null;
                    var album = track.TryGetProperty("album", out var al) ? al.GetString() : null;

                    if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(artist))
                    {
                        tracks.Add(TrackIdentity.Create(title, artist, album));
                    }
                }
            }

            Logger.LogInformation("[ParseReco] Parsed {Count} tracks", tracks.Count);
            return new LlmRecommendationResult(narrative, tracks);
        }
        catch (JsonException ex)
        {
            return ParseFailed(ex, rawJson);
        }
        catch (InvalidOperationException ex)
        {
            // A value of the wrong JSON kind, e.g. a numeric narrative or a non-object track.
            return ParseFailed(ex, rawJson);
        }
    }

    private LlmRecommendationResult ParseFailed(Exception ex, string rawJson)
    {
        Logger.LogError(ex, "[ParseReco] Failed to parse JSON: {Raw}", rawJson);
        return new LlmRecommendationResult(string.Empty, []);
    }

    /// <summary>Returns the first positive <c>error.details[].retryDelay</c> (e.g. <c>"5s"</c>), or <see langword="null"/>.</summary>
    internal static TimeSpan? ParseRetryDelay(string errorBody)
    {
        try
        {
            using var document = JsonDocument.Parse(errorBody);
            foreach (var detail in document.RootElement.GetProperty("error").GetProperty("details").EnumerateArray())
            {
                if (detail.TryGetProperty("retryDelay", out var value) && TryParseSeconds(value, out var delay))
                {
                    return delay;
                }
            }
        }
        // A malformed or unexpectedly shaped error body just means "use the fallback delay".
        catch (JsonException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (KeyNotFoundException)
        {
        }

        return null;
    }

    private static bool TryParseSeconds(JsonElement value, out TimeSpan delay)
    {
        delay = default;
        var raw = value.ValueKind == JsonValueKind.String ? value.GetString()! : string.Empty;
        if (!raw.EndsWith('s')
            || !double.TryParse(raw[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
            || seconds <= 0)
        {
            return false;
        }

        delay = TimeSpan.FromSeconds(seconds);
        return true;
    }

    private async Task<HttpResponseMessage> SendAsync(
        Func<CancellationToken, Task<HttpResponseMessage>> sendRequest,
        CancellationToken cancellationToken)
    {
        try
        {
            return await sendRequest(cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            // The message is deliberately generic: transport messages are not ours to vouch for.
            throw new LlmProviderException(
                ProviderName, $"{ProviderName} request failed.", (int?)ex.StatusCode, ex.StatusCode is null, ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LlmProviderException(ProviderName, $"{ProviderName} request timed out.", null, true, ex);
        }
    }

    private static string Redact(string text, string? secret) =>
        string.IsNullOrEmpty(secret) ? text : text.Replace(secret, Redaction, StringComparison.Ordinal);
}
