namespace ConCal.Llm.Parsing;

/// <summary>
/// Retryable LLM response validation failure (Epic #96 FR-6). The message is always one of a fixed set of safe
/// category strings and never carries response text, artist strings, or id values. No inner exception is ever
/// chained: <c>System.Text.Json</c> exception messages echo response content (e.g. an invalid literal's full text).
/// </summary>
internal sealed class LlmResponseValidationException(string category) : Exception(category)
{
    /// <summary>The safe failure category (identical to <see cref="Exception.Message"/>).</summary>
    public string Category { get; } = category;
}
