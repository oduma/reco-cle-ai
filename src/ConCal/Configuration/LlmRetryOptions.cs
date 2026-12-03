namespace ConCal.Configuration;

/// <summary>LLM retry/backoff policy, nested under <c>Llm:Retry</c>.</summary>
public sealed class LlmRetryOptions
{
    public const string SectionName = "Retry";

    public int MaxRetries { get; set; } = 5;

    public int InitialBackoffMs { get; set; } = 1000;

    public int MaxBackoffMs { get; set; } = 60000;

    public bool UseJitter { get; set; } = true;
}
