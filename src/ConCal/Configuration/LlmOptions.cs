namespace ConCal.Configuration;

/// <summary>LLM batching and throttling. Credentials are never part of configuration (see FR-4).</summary>
public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public string Model { get; set; } = "gemini-3.5-flash-lite";

    public int CreditBatchSize { get; set; } = 100;

    public int AlbumBatchSize { get; set; } = 100;

    public int TrackBatchSize { get; set; } = 50;

    public int MaxConcurrency { get; set; } = 2;

    public int RequestTimeoutSeconds { get; set; } = 60;

    public int MinDelayBetweenRequestsMs { get; set; } = 250;

    public int MaxConsecutiveBatchFailures { get; set; } = 5;

    public LlmRetryOptions Retry { get; set; } = new();
}
