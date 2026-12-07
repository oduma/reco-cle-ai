namespace ConCal.Llm.Transport;

/// <summary>
/// Normalized, leak-free Gemini transport failure. The message never echoes the original exception or the raw
/// response body: beyond the HTTP status it carries only the safe provider detail extracted by
/// <see cref="GoogleApiErrorReader"/> (allowlisted status, key-redacted sanitized message).
/// An SDK <c>ApiException</c> (whose message echoes the provider response body) is never chained, so the inner
/// exception is <see langword="null"/> for HTTP-status failures; only a no-response network failure
/// (<see cref="HttpRequestException"/>, which carries no body) is kept as <see cref="Exception.InnerException"/>.
/// </summary>
internal sealed class GeminiTransportException(
    int? httpStatusCode,
    string? retryAfter,
    Exception? innerException = null,
    string? providerStatus = null,
    string? providerMessage = null)
    : Exception(BuildMessage(httpStatusCode, providerStatus, providerMessage), innerException)
{
    /// <summary>The HTTP status code, or <see langword="null"/> when no response was received.</summary>
    public int? HttpStatusCode { get; } = httpStatusCode;

    /// <summary>The raw <c>Retry-After</c> header value, or <see langword="null"/> when absent.</summary>
    public string? RetryAfter { get; } = retryAfter;

    /// <summary>The allowlisted Google <c>error.status</c>, or <see langword="null"/>.</summary>
    public string? ProviderStatus { get; } = providerStatus;

    /// <summary>The key-redacted, sanitized, bounded Google <c>error.message</c>, or <see langword="null"/>.</summary>
    public string? ProviderMessage { get; } = providerMessage;

    private static string BuildMessage(int? httpStatusCode, string? providerStatus, string? providerMessage) =>
        httpStatusCode is { } status
            ? "Gemini request failed with " + ProviderErrorText.Describe(status, providerStatus, providerMessage)
            : "Gemini request failed without an HTTP response.";
}
