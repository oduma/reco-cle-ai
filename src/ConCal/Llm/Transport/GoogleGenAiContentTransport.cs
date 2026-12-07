using ConCal.Configuration;
using Google.GenAI;
using Google.GenAI.Types;

namespace ConCal.Llm.Transport;

/// <summary>
/// <see cref="IGeminiContentTransport"/> over the <c>Google.GenAI</c> SDK.
/// Song credit, album, and title metadata strings are sent to the Google Gemini API (Epic #94 security advisory).
/// </summary>
/// <remarks>
/// The API key is obtained only from <see cref="IGeminiApiKeyGuard"/>, lazily on the first call, and is sent by the
/// SDK as the <c>x-goog-api-key</c> header; the same key is handed to <see cref="RetryAfterCapturingHandler"/> so it
/// is redacted from any captured provider error message. The SDK's hidden retries are disabled so that retry policy stays with the
/// caller. Nothing in this layer logs headers, prompts, or bodies.
/// </remarks>
internal sealed class GoogleGenAiContentTransport : IGeminiContentTransport
{
    private readonly IGeminiApiKeyGuard _guard;
    private readonly Func<HttpMessageHandler> _primaryHandlerFactory;
    private readonly Lock _clientLock = new();
    private Client? _client;

    /// <summary>Production constructor: talks to the network through a <see cref="SocketsHttpHandler"/>.</summary>
    public GoogleGenAiContentTransport(IGeminiApiKeyGuard guard)
        : this(guard, CreateDefaultHandler)
    {
    }

    /// <summary>Creates the transport over a caller-supplied primary handler (the test seam).</summary>
    public GoogleGenAiContentTransport(IGeminiApiKeyGuard guard, Func<HttpMessageHandler> primaryHandlerFactory)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(primaryHandlerFactory);
        _guard = guard;
        _primaryHandlerFactory = primaryHandlerFactory;
    }

    /// <inheritdoc />
    public async Task<string?> GenerateAsync(
        string model, string userPayloadJson, GenerateContentConfig config, CancellationToken cancellationToken)
    {
        var client = GetOrCreateClient();
        var slot = new RetryAfterSlot();
        RetryAfterCapturingHandler.Current = slot;

        try
        {
            var response = await client.Models
                .GenerateContentAsync(model, userPayloadJson, config, cancellationToken)
                .ConfigureAwait(false);
            return response.Text;
        }
        catch (ApiException ex)
        {
            // ApiException.Message echoes the provider response body: keep only status, Retry-After and the safe
            // provider detail captured by RetryAfterCapturingHandler, never the cause.
            throw new GeminiTransportException(
                ex.StatusCode,
                slot.RetryAfter,
                providerStatus: slot.ProviderStatus,
                providerMessage: slot.ProviderMessage);
        }
        catch (HttpRequestException ex)
        {
            throw new GeminiTransportException((int?)ex.StatusCode, slot.RetryAfter, ex);
        }
    }

    /// <summary>The production primary handler; pooled connections are recycled so DNS changes are honoured.</summary>
    internal static SocketsHttpHandler CreateDefaultHandler() => new()
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    };

    private Client GetOrCreateClient()
    {
        lock (_clientLock)
        {
            return _client ??= CreateClient(_guard.GetRequiredApiKey());
        }
    }

    private Client CreateClient(string apiKey) => new(
        vertexAI: false,
        apiKey: apiKey,
        httpOptions: new HttpOptions { RetryOptions = new HttpRetryOptions { Attempts = 1 } },
        clientOptions: new ClientOptions
        {
            // The caller's per-attempt timeout is the only timeout; HttpClient's hidden 100 s default is disabled.
            HttpClientFactory = () => new HttpClient(
                new RetryAfterCapturingHandler(apiKey) { InnerHandler = _primaryHandlerFactory() })
            {
                Timeout = Timeout.InfiniteTimeSpan,
            },
        });
}
