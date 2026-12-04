namespace ConCal.Observability.Reports;

/// <summary>Values printed in the PRD §6.2 Final Run Report.</summary>
/// <param name="RemainingPending">Pending tracks scoped to the current Clementine library.</param>
/// <param name="OrphanedPending">Pending rows whose filename is no longer in the Clementine library.</param>
internal sealed record FinalRunReport(
    RunOutcome Outcome,
    Pass2Status Pass2,
    int TracksProcessedThisRun,
    int TotalProcessed,
    int RemainingPending,
    int OrphanedPending,
    int TotalConnections,
    int DistinctArtists,
    StageTelemetrySnapshot CreditStage,
    StageTelemetrySnapshot AlbumStage,
    StageTelemetrySnapshot TrackStage,
    TimeSpan TotalElapsed)
{
    public int TotalRequests => CreditStage.Requests + AlbumStage.Requests + TrackStage.Requests;

    public int TotalRetries => CreditStage.Retries + AlbumStage.Retries + TrackStage.Retries;

    public int TotalFailedBatches => CreditStage.FailedBatches + AlbumStage.FailedBatches + TrackStage.FailedBatches;
}
