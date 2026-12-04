using ConCal.Observability.Reports;

namespace ConCal.Pipeline.Stages;

/// <summary>Outcome of one Stage 1C run.</summary>
/// <param name="CommittedTracks">Tracks committed (marked processed) by this run.</param>
/// <param name="UnresolvedTitles">Titled tracks left pending because the LLM returned no result for their Id.</param>
/// <param name="Telemetry">The stage's telemetry; <c>ItemsResolved</c> equals <paramref name="CommittedTracks"/>.</param>
internal sealed record TrackStageResult(int CommittedTracks, int UnresolvedTitles, StageTelemetry Telemetry);
