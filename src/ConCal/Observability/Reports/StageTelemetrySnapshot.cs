namespace ConCal.Observability.Reports;

/// <summary>Immutable point-in-time copy of a <see cref="StageTelemetry"/>.</summary>
/// <param name="CompletedBatches">Batches finished in any way: success, failure or no-LLM.</param>
/// <param name="ItemsResolved">Newly resolved credits (1A), albums (1B) or committed tracks (1C).</param>
/// <param name="ItemsTotal">Items the stage set out to resolve (1C: eligible tracks).</param>
internal sealed record StageTelemetrySnapshot(
    int Requests,
    int Retries,
    int FailedBatches,
    int CompletedBatches,
    int TotalBatches,
    int ItemsResolved,
    int ItemsTotal);
