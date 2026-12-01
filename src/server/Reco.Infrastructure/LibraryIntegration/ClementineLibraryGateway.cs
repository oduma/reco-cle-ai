using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.LibraryIntegration;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Infrastructure.LibraryIntegration;

/// <summary>
/// Read-only access to the user's Clementine library copy (Epic #3 FR-4.4), ported from the legacy
/// <c>ClementineService</c>. This is an external SQLite database opened directly with
/// <see cref="SqliteOpenMode.ReadOnly"/> — it is not part of <c>AppDbContext</c>.
/// </summary>
/// <remarks>
/// Scoped (it reads the scoped <see cref="IAppSettingsReader"/>); the inventory itself lives in the
/// Singleton <see cref="ClementineInventoryCache"/>, keyed by <c>CLEMENTINE_DB_PATH</c>.
/// </remarks>
internal sealed class ClementineLibraryGateway(
    ClementineInventoryCache cache,
    IAppSettingsReader settings,
    ILogger<ClementineLibraryGateway> logger) : IClementineLibraryGateway
{
    private const double NanosecondsPerSecond = 1_000_000_000.0;

    private static readonly SettingKey DbPathKey = SettingKey.Create(AppSettingKeys.ClementineDbPath);

    /// <exception cref="FileNotFoundException"><c>CLEMENTINE_DB_PATH</c> is blank or the file does not exist.</exception>
    public async Task<IReadOnlyList<LocalTrackRecord>> LoadInventoryAsync(CancellationToken cancellationToken = default)
    {
        var dbPath = await settings.GetStringAsync(DbPathKey, string.Empty, cancellationToken);
        return await cache.GetOrLoadAsync(dbPath, ReadInventoryAsync, cancellationToken);
    }

    /// <summary>Builds the read-only connection string (pooling off, so no handle outlives a load).</summary>
    internal static string BuildConnectionString(string dbPath) =>
        new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString();

    private async Task<IReadOnlyList<LocalTrackRecord>> ReadInventoryAsync(string dbPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(dbPath))
        {
            logger.LogWarning("[Clementine] Database copy not found at {Path}", dbPath);
            throw new FileNotFoundException($"Clementine database copy not found at: {dbPath}", dbPath);
        }

        await using var connection = new SqliteConnection(BuildConnectionString(dbPath));
        await connection.OpenAsync(cancellationToken);

        var durationColumn = await DetectDurationColumnAsync(connection, cancellationToken);
        logger.LogInformation("[Clementine] Duration column resolved: {Column}", durationColumn ?? "(none)");

        var selectDuration = durationColumn is null ? string.Empty : $", {durationColumn}";

        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT title, artist, album, filename{selectDuration}
            FROM songs
            WHERE title  IS NOT NULL AND title  != ''
              AND artist IS NOT NULL AND artist != ''
            """;

        var tracks = new List<LocalTrackRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var title = reader.GetString(0);
            var artist = reader.GetString(1);
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(artist))
            {
                continue;
            }

            tracks.Add(LocalTrackRecord.Create(
                TrackIdentity.Create(title, artist, ReadNullableString(reader, 2)),
                ReadNullableString(reader, 3),
                durationColumn is null ? null : ReadDurationSeconds(reader)));
        }

        logger.LogInformation("[Clementine] Loaded {Count} tracks from local library at {Path}", tracks.Count, dbPath);
        return tracks;
    }

    private static string? ReadNullableString(SqliteDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    /// <summary>Reads the duration column (ordinal 4, nanoseconds); a missing or non-positive value is unknown.</summary>
    private static double? ReadDurationSeconds(SqliteDataReader reader)
    {
        if (reader.IsDBNull(4))
        {
            return null;
        }

        var nanoseconds = reader.GetInt64(4);
        return nanoseconds > 0 ? nanoseconds / NanosecondsPerSecond : null;
    }

    private static async Task<string?> DetectDurationColumnAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT name FROM pragma_table_info('songs')
            WHERE  name IN ('lengthnanosec', 'length')
            ORDER  BY CASE name WHEN 'lengthnanosec' THEN 0 ELSE 1 END
            LIMIT  1;
            """;
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }
}
