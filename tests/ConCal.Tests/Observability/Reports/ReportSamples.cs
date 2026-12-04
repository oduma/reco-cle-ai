using ConCal.Observability.Reports;

namespace ConCal.Tests.Observability.Reports;

/// <summary>Shared report fixtures with known, hand-checked values.</summary>
internal static class ReportSamples
{
    public static StartupSummary Startup(
        string clementineDbPath = @"C:\music\clementine.db",
        string outputDbPath = @"C:\out\music_connections.db",
        IReadOnlyList<string>? configFiles = null) =>
        new(
            LoadedConfigFiles: configFiles ?? ["appsettings.json", "appsettings.Local.json"],
            ClementineDbPath: clementineDbPath,
            OutputDbPath: outputDbPath,
            Model: "gemini-2.5-flash",
            TotalLibrarySongs: 1234,
            AlreadyProcessed: 1000,
            Pending: 234,
            OrphanedPending: 5,
            CachedCredits: 10,
            UncachedCredits: 5,
            CachedAlbums: 3,
            UncachedAlbums: 2);

    public static Pass2Summary Pass2() =>
        new(DistinctBefore: 1500, MergedVariants: 20, RenamedVariants: 7, DistinctAfter: 1480, UpdatedRows: 3210,
            Elapsed: TimeSpan.FromSeconds(12));

    public static FinalRunReport FinalReport(RunOutcome outcome, Pass2Status pass2) =>
        new(
            Outcome: outcome,
            Pass2: pass2,
            TracksProcessedThisRun: 1200,
            TotalProcessed: 5000,
            RemainingPending: 34,
            OrphanedPending: 2,
            TotalConnections: 12345,
            DistinctArtists: 1480,
            CreditStage: new StageTelemetrySnapshot(10, 2, 1, 10, 10, 90, 100),
            AlbumStage: new StageTelemetrySnapshot(5, 0, 0, 5, 5, 50, 50),
            TrackStage: new StageTelemetrySnapshot(40, 3, 2, 45, 45, 1200, 1250),
            TotalElapsed: new TimeSpan(1, 2, 3));
}
