namespace ConCal.Observability.Reports;

/// <summary>Values printed in the PRD §6.2 Pass 2 Summary.</summary>
internal sealed record Pass2Summary(
    int DistinctBefore,
    int MergedVariants,
    int RenamedVariants,
    int DistinctAfter,
    int UpdatedRows,
    TimeSpan Elapsed);
