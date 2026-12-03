using ConCal.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace ConCal.Tests.Persistence.TestSupport;

/// <summary>
/// A real temp <c>clementine.db</c> with a minimal <c>songs</c> table (the six credit columns plus an unrelated
/// <c>rating</c> column) in the default rollback-journal mode. Disposal clears the connection pools and deletes
/// only the files and the directory this fixture created.
/// </summary>
internal sealed class FakeClementineDatabase : IDisposable
{
    private const string DatabaseFileName = "clementine.db";

    private static readonly string[] SidecarSuffixes = ["-wal", "-shm", "-journal"];

    private bool _disposed;

    public FakeClementineDatabase()
    {
        DirectoryPath = Path.Combine(Path.GetTempPath(), "concal-clem-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DirectoryPath);
        FilePath = Path.Combine(DirectoryPath, DatabaseFileName);

        Execute(
            """
            CREATE TABLE songs (
                filename TEXT,
                title TEXT,
                artist TEXT,
                albumartist TEXT,
                album TEXT,
                composer TEXT,
                rating REAL
            )
            """);
    }

    /// <summary>The unique directory that holds the database file.</summary>
    public string DirectoryPath { get; }

    /// <summary>The absolute path of the <c>clementine.db</c> file.</summary>
    public string FilePath { get; }

    /// <summary>Builds options pointing <see cref="DatabaseOptions.ClementineDbPath"/> at <paramref name="path"/>.</summary>
    public static IOptions<ConCalOptions> OptionsFor(string path) =>
        Options.Create(new ConCalOptions { Database = new DatabaseOptions { ClementineDbPath = path } });

    /// <summary>Inserts one song row; <see langword="null"/> values are stored as SQL <c>NULL</c>.</summary>
    public void AddSong(
        string? filename,
        string? title,
        string? artist,
        string? albumArtist,
        string? album,
        string? composer)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO songs (filename, title, artist, albumartist, album, composer, rating)
            VALUES ($filename, $title, $artist, $albumartist, $album, $composer, 0.5)
            """;
        command.Parameters.AddWithValue("$filename", (object?)filename ?? DBNull.Value);
        command.Parameters.AddWithValue("$title", (object?)title ?? DBNull.Value);
        command.Parameters.AddWithValue("$artist", (object?)artist ?? DBNull.Value);
        command.Parameters.AddWithValue("$albumartist", (object?)albumArtist ?? DBNull.Value);
        command.Parameters.AddWithValue("$album", (object?)album ?? DBNull.Value);
        command.Parameters.AddWithValue("$composer", (object?)composer ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SqliteConnection.ClearAllPools();

        DeleteIfExists(FilePath);
        foreach (var suffix in SidecarSuffixes)
        {
            DeleteIfExists(FilePath + suffix);
        }

        if (Directory.Exists(DirectoryPath))
        {
            Directory.Delete(DirectoryPath, recursive: false);
        }
    }

    private void Execute(string sql)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(
            new SqliteConnectionStringBuilder { DataSource = FilePath, Pooling = false }.ToString());
        connection.Open();
        return connection;
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
