using Microsoft.Data.Sqlite;

namespace ConCal.Tests.Integration.TestSupport;

/// <summary>One <c>song_artist_connections</c> row exactly as stored.</summary>
internal sealed record ConnectionRow(
    string Title,
    string FilePath,
    string DirectoryPath,
    string Album,
    long IsCollection,
    string ArtistName,
    long ArtistRankOrder,
    string ArtistType);

/// <summary>
/// Read-only raw SQL over <c>music_connections.db</c>. Every query clears the process-wide pools first (the
/// run's pooled EF connections are idle by then) and opens its own unpooled read-only connection.
/// </summary>
internal sealed class OutputDbAssertions(string path)
{
    public string Path { get; } = path;

    /// <summary>filename to processed flag (0/1).</summary>
    public IReadOnlyDictionary<string, long> ProcessingStatus() =>
        Query("SELECT filename, processed FROM processing_status", r => (r.GetString(0), r.GetInt64(1)))
            .ToDictionary(row => row.Item1, row => row.Item2, StringComparer.Ordinal);

    public IReadOnlyList<ConnectionRow> Connections() =>
        Query(
            """
            SELECT title, file_path, directory_path, album, is_collection, artist_name, artist_rank_order, artist_type
            FROM song_artist_connections
            ORDER BY file_path, artist_rank_order
            """,
            r => new ConnectionRow(
                r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3),
                r.GetInt64(4), r.GetString(5), r.GetInt64(6), r.GetString(7)));

    public IReadOnlyList<ConnectionRow> ConnectionsFor(string filePath) =>
        [.. Connections().Where(row => row.FilePath == filePath)];

    public IReadOnlyList<string> CachedCreditKeys() =>
        Query("SELECT credit_key FROM credit_decomposition_cache ORDER BY credit_key", r => r.GetString(0));

    public IReadOnlyList<string> CachedAlbumKeys() =>
        Query("SELECT album_key FROM album_curator_cache ORDER BY album_key", r => r.GetString(0));

    public long Count(string table) =>
        Query($"SELECT COUNT(*) FROM {table}", r => r.GetInt64(0)).Single();

    /// <summary>The integrity rule behind every interrupted run: a pending song never has a connection row.</summary>
    public void AssertNoRowsForPendingSongs()
    {
        var pending = ProcessingStatus().Where(s => s.Value == 0).Select(s => s.Key).ToHashSet(StringComparer.Ordinal);
        Connections().Where(row => pending.Contains(row.FilePath)).Should().BeEmpty();
    }

    private List<T> Query<T>(string sql, Func<SqliteDataReader, T> map)
    {
        SqliteConnection.ClearAllPools();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        List<T> rows = [];
        while (reader.Read())
        {
            rows.Add(map(reader));
        }

        return rows;
    }
}
