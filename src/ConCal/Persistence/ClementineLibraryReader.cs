using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace ConCal.Persistence;

/// <summary>
/// Reads every song from the Clementine library through a read-only, unpooled SQLite connection. Values are
/// returned verbatim (no trimming, decoding, or filtering); SQL <c>NULL</c> maps to <see cref="string.Empty"/>.
/// The database file is never created or modified.
/// </summary>
internal sealed class ClementineLibraryReader : IClementineLibraryReader
{
    private const string SelectSongsSql =
        "SELECT filename, title, artist, albumartist, album, composer FROM songs ORDER BY filename";

    private readonly string _path;

    public ClementineLibraryReader(IOptions<ConCalOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _path = options.Value.Database.ClementineDbPath.Trim();
    }

    public async Task<IReadOnlyList<ClementineSong>> ReadAllSongsAsync(CancellationToken cancellationToken = default)
    {
        if (_path.Length == 0)
        {
            throw new InvalidOperationException("The Clementine database path is not configured.");
        }

        if (!File.Exists(_path))
        {
            throw new FileNotFoundException("The Clementine database file does not exist.", _path);
        }

        await using var connection = new SqliteConnection(BuildConnectionString(_path));
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = SelectSongsSql;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        List<ClementineSong> songs = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            songs.Add(new ClementineSong(
                ReadText(reader, 0),
                ReadText(reader, 1),
                ReadText(reader, 2),
                ReadText(reader, 3),
                ReadText(reader, 4),
                ReadText(reader, 5)));
        }

        return songs;
    }

    /// <summary>Builds a read-only, unpooled connection string for <paramref name="path"/>.</summary>
    internal static string BuildConnectionString(string path) =>
        new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString();

    private static string ReadText(SqliteDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? string.Empty : reader.GetString(ordinal);
}
