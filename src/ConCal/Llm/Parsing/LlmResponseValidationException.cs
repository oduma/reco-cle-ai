using System.Text.Json;

namespace ConCal.Llm.Parsing;

/// <summary>
/// Retryable LLM response validation failure (Epic #96 FR-6). The message is always one of a fixed set of safe
/// category strings and never carries response text, artist strings, or id values. A <see cref="JsonException"/>
/// may be kept as <see cref="Exception.InnerException"/>, but its message is never copied.
/// </summary>
internal sealed class LlmResponseValidationException(string category, JsonException? innerException = null)
    : Exception(category, innerException)
{
    /// <summary>The safe failure category (identical to <see cref="Exception.Message"/>).</summary>
    public string Category { get; } = category;
}
