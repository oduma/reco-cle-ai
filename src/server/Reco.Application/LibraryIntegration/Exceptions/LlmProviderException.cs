namespace Reco.Application.LibraryIntegration.Exceptions;

/// <summary>
/// Provider-neutral failure of an LLM gateway (Gemini or Ollama). Gateways translate HTTP and transport
/// errors into this exception so Application handlers and the API can classify them without depending
/// on <c>System.Net.Http</c>. Owned by Phase 3B (#3).
/// </summary>
/// <param name="providerName">The provider that failed, e.g. <c>Gemini</c> or <c>Ollama</c>.</param>
/// <param name="message">The error message.</param>
/// <param name="statusCode">The HTTP status code returned by the provider, or <see langword="null"/> when none was received.</param>
/// <param name="isTransientConnectionFailure">
/// <see langword="true"/> for a network failure without a status code, or an HTTP timeout the caller did not cancel.
/// </param>
/// <param name="innerException">The underlying exception, if any.</param>
public sealed class LlmProviderException(
    string providerName,
    string message,
    int? statusCode = null,
    bool isTransientConnectionFailure = false,
    Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>The HTTP status code that signals provider rate limiting.</summary>
    public const int RateLimitedStatusCode = 429;

    /// <summary>Gets the provider that failed.</summary>
    public string ProviderName { get; } = providerName;

    /// <summary>Gets the provider HTTP status code, or <see langword="null"/> when none was received.</summary>
    public int? StatusCode { get; } = statusCode;

    /// <summary>Gets a value indicating whether the provider rejected the call with HTTP 429.</summary>
    public bool IsRateLimited => StatusCode == RateLimitedStatusCode;

    /// <summary>Gets a value indicating whether the failure was a transient connection failure or timeout.</summary>
    public bool IsTransientConnectionFailure { get; } = isTransientConnectionFailure;
}
