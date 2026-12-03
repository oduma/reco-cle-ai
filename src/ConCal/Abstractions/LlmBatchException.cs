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
    public LlmBatchException(string message, bool isTransient, int retryCount, int? httpStatusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        IsTransient = isTransient;
        RetryCount = retryCount;
        HttpStatusCode = httpStatusCode;
    }

    /// <summary>Whether the final failure was transient.</summary>
    public bool IsTransient { get; }

    /// <summary>Retries actually performed before giving up; 0 means none (CN-3).</summary>
    public int RetryCount { get; }

    /// <summary>The last HTTP status code, or <see langword="null"/> when none was received.</summary>
    public int? HttpStatusCode { get; }
}
