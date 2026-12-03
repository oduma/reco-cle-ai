namespace ConCal.Configuration;

/// <summary>Console logging verbosity and progress cadence.</summary>
public sealed class LoggingOptions
{
    public const string SectionName = "Logging";

    public string MinimumLevel { get; set; } = "Information";

    public int ProgressReportEveryNBatches { get; set; } = 1;
}
