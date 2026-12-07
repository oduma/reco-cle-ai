namespace ConCal.Abstractions;

/// <summary>
/// Thrown by <see cref="IConCalLlmGateway"/> when a batch fails permanently or exhausts its retries.
/// The message must never embed the API key or the full prompt (CN-4).
/// </summary>
public sealed class LlmBatchException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">A safe diagnostic message: no API key, no full prompt (CN-4).</param>
    /// <param name="isTransient">Whether the final failure was transient (e.g. 429, 5xx, timeout).</param>
    /// <param name="retryCount">Retries actually performed before giving up; 0 means none (CN-3).</param>
    /// <param name="httpStatusCode">The last HTTP status code, when one was received.</param>
    /// <param name="innerException">The underlying cause, if any.</param>
    /// <param name="providerStatus">The allowlisted provider error status (e.g. <c>PERMISSION_DENIED</c>), if any.</param>
    /// <param name="providerMessage">The key-redacted, sanitized, bounded provider error message, if any.</param>
    public LlmBatchException(
        string message,
        bool isTransient,
        int retryCount,
        int? httpStatusCode = null,
        Exception? innerException = null,
        string? providerStatus = null,
        string? providerMessage = null)
        : base(message, innerException)
    {
        IsTransient = isTransient;
        RetryCount = retryCount;
        HttpStatusCode = httpStatusCode;
        ProviderStatus = providerStatus;
        ProviderMessage = providerMessage;
    }

    /// <summary>Whether the final failure was transient.</summary>
    public bool IsTransient { get; }

    /// <summary>Retries actually performed before giving up; 0 means none (CN-3).</summary>
    public int RetryCount { get; }

    /// <summary>The last HTTP status code, or <see langword="null"/> when none was received.</summary>
    public int? HttpStatusCode { get; }

    /// <summary>The allowlisted provider error status (e.g. <c>PERMISSION_DENIED</c>), or <see langword="null"/>.</summary>
    public string? ProviderStatus { get; }

    /// <summary>The key-redacted, sanitized, bounded provider error message, or <see langword="null"/>.</summary>
    public string? ProviderMessage { get; }
}
