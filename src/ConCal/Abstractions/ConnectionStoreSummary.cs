namespace ConCal.Abstractions;

/// <summary>Aggregate counts returned by <see cref="IConnectionsStore.GetSummaryAsync"/>.</summary>
/// <param name="TotalSongs">Total tracked songs.</param>
/// <param name="ProcessedSongs">Songs whose connections are committed.</param>
/// <param name="PendingSongs">Songs still awaiting processing.</param>
/// <param name="TotalConnections">Stored song-artist connection rows.</param>
/// <param name="DistinctArtists">Distinct artist names across all connections.</param>
public sealed record ConnectionStoreSummary(int TotalSongs, int ProcessedSongs, int PendingSongs, int TotalConnections, int DistinctArtists);
