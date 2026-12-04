namespace ConCal.Observability.Reports;

/// <summary>Values printed in the PRD §6.2 Startup Summary before Stage 1A starts.</summary>
/// <param name="Pending">Pending songs scoped to the current Clementine library.</param>
/// <param name="OrphanedPending">Pending rows whose filename is no longer in the Clementine library.</param>
internal sealed record StartupSummary(
    IReadOnlyList<string> LoadedConfigFiles,
    string ClementineDbPath,
    string OutputDbPath,
    string Model,
    int TotalLibrarySongs,
    int AlreadyProcessed,
    int Pending,
    int OrphanedPending,
    int CachedCredits,
    int UncachedCredits,
    int CachedAlbums,
    int UncachedAlbums);
