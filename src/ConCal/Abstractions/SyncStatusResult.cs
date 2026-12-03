namespace ConCal.Abstractions;

/// <summary>Outcome of <see cref="IConnectionsStore.SyncProcessingStatusAsync"/>.</summary>
/// <param name="TotalSongs">Total filenames tracked after the sync.</param>
/// <param name="NewlyAdded">Filenames registered by this sync.</param>
/// <param name="AlreadyProcessed">Tracked filenames already committed.</param>
/// <param name="PendingCount">Tracked filenames still awaiting processing.</param>
public sealed record SyncStatusResult(int TotalSongs, int NewlyAdded, int AlreadyProcessed, int PendingCount);
