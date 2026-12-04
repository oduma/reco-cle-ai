using Microsoft.Data.Sqlite;

namespace ConCal.Persistence;

/// <summary>Builds the read-write connection string for the output database (<c>music_connections.db</c>).</summary>
internal static class OutputDbConnectionString
{
    /// <summary>Seconds a command waits; Microsoft.Data.Sqlite also uses it as the SQLite busy timeout.</summary>
    public const int DefaultTimeoutSeconds = 30;

    /// <summary>
    /// <see cref="SqliteOpenMode.ReadWriteCreate"/> over the trimmed <paramref name="outputDbPath"/>. The busy timeout
    /// guards cross-process <c>SQLITE_BUSY</c>; in-process writers are already serialised by the store.
    /// </summary>
    public static string Build(string outputDbPath) =>
        new SqliteConnectionStringBuilder
        {
            DataSource = outputDbPath.Trim(),
            Mode = SqliteOpenMode.ReadWriteCreate,
            DefaultTimeout = DefaultTimeoutSeconds,
        }.ToString();
}
