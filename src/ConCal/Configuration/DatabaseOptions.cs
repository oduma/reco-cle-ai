namespace ConCal.Configuration;

/// <summary>Database file locations. The two paths must never resolve to the same file.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public string ClementineDbPath { get; set; } = string.Empty;

    public string OutputDbPath { get; set; } = "./music_connections.db";
}
