namespace ConCal.Llm.Transport;

/// <summary>
/// Normalized, leak-free Gemini transport failure. The message is fixed and never echoes the original exception.
/// An SDK <c>ApiException</c> (whose message echoes the provider response body) is never chained, so the inner
/// exception is <see langword="null"/> for HTTP-status failures; only a no-response network failure
/// (<see cref="HttpRequestException"/>, which carries no body) is kept as <see cref="Exception.InnerException"/>.
/// </summary>
internal sealed class GeminiTransportException(int? httpStatusCode, string? retryAfter, Exception? innerException = null)
    : Exception(BuildMessage(httpStatusCode), innerException)
{
    /// <summary>The HTTP status code, or <see langword="null"/> when no response was received.</summary>
    public int? HttpStatusCode { get; } = httpStatusCode;

    /// <summary>The raw <c>Retry-After</c> header value, or <see langword="null"/> when absent.</summary>
    public string? RetryAfter { get; } = retryAfter;

    private static string BuildMessage(int? httpStatusCode) => httpStatusCode is { } status
        ? $"Gemini request failed with HTTP {status}."
        : "Gemini request failed without an HTTP response.";
}
