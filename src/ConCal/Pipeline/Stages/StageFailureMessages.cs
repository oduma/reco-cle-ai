using System.Globalization;
using ConCal.Abstractions;
using ConCal.Observability;
using ConCal.Observability.Reports;
using ConCal.Pipeline.Execution;

namespace ConCal.Pipeline.Stages;

/// <summary>
/// The single source of the Pass 1 stage diagnostic lines (failure, circuit breaker, halt, omitted results,
/// nothing-to-do). Every untrusted fragment (LLM error message, cache keys, filenames) is sanitized here.
/// A failure line reads only <see cref="Exception.Message"/> and the typed properties of
/// <see cref="LlmBatchException"/>; it never touches the inner exception or the stack trace.
/// </summary>
internal static class StageFailureMessages
{
    public const string NoEligibleTracks = "Stage 1C: nothing to commit (no eligible tracks)";

    private const int MaxMessageLength = 300;
    private const int MaxListedKeys = 20;
    private const int MaxKeyLength = 120;
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static string HaltReason(PipelineRunState state) => state switch
    {
        { IsShutdownRequested: true } => "cancelled by user",
        { IsFatalErrorHalted: true } => "halted by fatal LLM error",
        _ => "halted by circuit breaker",
    };

    /// <summary>
    /// HTTP 401/403 (authentication, permission, revoked key) and 404 (unknown model or endpoint) reject every batch
    /// identically, so they halt the run at once instead of feeding the consecutive-failure breaker.
    /// </summary>
    public static bool IsFatalStatus(int? httpStatusCode) => httpStatusCode is 401 or 403 or 404;

    public static string FatalErrorHalted(int httpStatusCode) => httpStatusCode == 404
        ? "Run halted immediately on fatal HTTP 404 (model/endpoint not found); verify Llm:Model in configuration before retrying. No further batches will be started."
        : string.Create(Invariant,
            $"Run halted immediately on fatal HTTP {httpStatusCode} (authentication/permission error); check GEMINI_API_KEY and Gemini API access before retrying. No further batches will be started.");

    public static string NothingToResolve(PipelineStage stage, int cachedCount)
    {
        var (label, noun) = Describe(stage);
        return string.Create(Invariant, $"{label}: nothing to resolve (all {cachedCount} {noun} cached)");
    }

    public static string BatchFailed(
        PipelineStage stage, int batchNumber, int totalBatches, LlmBatchException exception, IEnumerable<string> affectedKeys)
    {
        var (_, noun) = Describe(stage);
        var status = exception.HttpStatusCode?.ToString(Invariant) ?? "n/a";
        var transient = exception.IsTransient ? "true" : "false";
        var message = ConsoleTextSanitizer.Sanitize(exception.Message, MaxMessageLength);
        var terminator = message.EndsWith('.') ? " " : ". ";

        return string.Create(Invariant,
            $"{stage.DisplayName()} batch {batchNumber}/{totalBatches} failed (HTTP {status}, transient={transient}, retries={exception.RetryCount}): "
            + $"{message}{terminator}"
            + $"Affected {noun}: {ConsoleTextSanitizer.JoinForLog(affectedKeys, MaxListedKeys, MaxKeyLength)}");
    }

    public static string CircuitBreakerTripped(int consecutiveFailures, int threshold) =>
        string.Create(Invariant,
            $"Circuit breaker tripped after {consecutiveFailures} consecutive failed batches (threshold {threshold}); no further batches will be started.");

    public static string ResultsOmitted(
        PipelineStage stage, int batchNumber, int totalBatches, int batchSize, IReadOnlyCollection<string> omittedKeys)
    {
        var (_, noun) = Describe(stage);
        return string.Create(Invariant,
            $"{stage.DisplayName()} batch {batchNumber}/{totalBatches}: no LLM result for {omittedKeys.Count} of {batchSize} {noun}; "
            + $"left unresolved: {ConsoleTextSanitizer.JoinForLog(omittedKeys, MaxListedKeys, MaxKeyLength)}");
    }

    private static (string Label, string Noun) Describe(PipelineStage stage) => stage switch
    {
        PipelineStage.CreditDecomposition => ("Stage 1A", "credits"),
        PipelineStage.AlbumCurators => ("Stage 1B", "albums"),
        PipelineStage.TrackAssembly => ("Stage 1C", "tracks"),
        _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "Undefined pipeline stage."),
    };
}
