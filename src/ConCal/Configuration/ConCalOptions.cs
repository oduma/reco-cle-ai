namespace ConCal.Configuration;

/// <summary>Root strongly-typed ConCal configuration (Epic #94 FR-3, Section 5.2).</summary>
public sealed class ConCalOptions
{
    public DatabaseOptions Database { get; set; } = new();

    public CollectionsOptions Collections { get; set; } = new();

    public FilteringOptions Filtering { get; set; } = new();

    public LlmOptions Llm { get; set; } = new();

    public NormalizationOptions Normalization { get; set; } = new();

    public LoggingOptions Logging { get; set; } = new();
}
