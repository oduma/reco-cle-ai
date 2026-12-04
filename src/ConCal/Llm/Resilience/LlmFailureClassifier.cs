using ConCal.Llm.Parsing;
using ConCal.Llm.Transport;
using Polly.Timeout;

namespace ConCal.Llm.Resilience;

/// <summary>Classified LLM attempt failure. <paramref name="Category"/> is a fixed, leak-free label.</summary>
internal sealed record LlmFailure(bool IsRetryable, int? HttpStatusCode, string Category);

/// <summary>Maps an attempt exception onto the Epic #96 FR-7.1 failure matrix.</summary>
/// <remarks>
/// Caller cancellation, <see cref="ConCal.Configuration.MissingGeminiApiKeyException"/> and
/// <see cref="ArgumentException"/> are filtered out by <see cref="LlmResilientExecutor"/> before classification; any
/// <see cref="OperationCanceledException"/> that reaches this classifier is therefore a per-attempt timeout.
/// </remarks>
internal static class LlmFailureClassifier
{
    private static readonly LlmFailure NetworkError = new(true, null, "network error");
    private static readonly LlmFailure Timeout = new(true, null, "timeout");
    private static readonly LlmFailure Unexpected = new(false, null, "unexpected error");

    /// <summary>Classifies <paramref name="ex"/>; never echoes exception messages.</summary>
    public static LlmFailure Classify(Exception ex) => ex switch
    {
        GeminiTransportException transport => FromStatus(transport.HttpStatusCode),
        HttpRequestException http => FromStatus((int?)http.StatusCode),
        IOException => NetworkError,
        TimeoutRejectedException or OperationCanceledException => Timeout,
        LlmResponseValidationException validation => new(true, null, $"invalid JSON response: {validation.Category}"),
        _ => Unexpected,
    };

    /// <summary>429 and 5xx are transient, other statuses are not, and no status at all is a network failure.</summary>
    private static LlmFailure FromStatus(int? status) => status switch
    {
        null => NetworkError,
        429 or (>= 500 and <= 599) => new(true, status, $"HTTP {status}"),
        _ => new(false, status, $"HTTP {status}"),
    };
}
