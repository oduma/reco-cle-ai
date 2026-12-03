using ConCal.Configuration;
using ConCal.Persistence;
using ConCal.Persistence.Entities;
using Microsoft.Extensions.Options;

namespace ConCal.Tests.Persistence.TestSupport;

/// <summary>Builds <see cref="ConnectionsStore"/> instances and seed data over a <see cref="TempSqliteDatabase"/>.</summary>
internal static class ConnectionsStoreTestFactory
{
    public static IOptions<ConCalOptions> OptionsFor(string outputDbPath) =>
        Options.Create(new ConCalOptions { Database = new DatabaseOptions { OutputDbPath = outputDbPath } });

    /// <summary>A store whose options path and context factory both target <paramref name="database"/>.</summary>
    public static ConnectionsStore Create(TempSqliteDatabase database) =>
        new(database.ContextFactory, OptionsFor(database.FilePath));

    /// <summary>A store over <paramref name="database"/> after <see cref="ConnectionsStore.InitializeAsync"/>.</summary>
    public static async Task<ConnectionsStore> CreateInitializedAsync(TempSqliteDatabase database)
    {
        var store = Create(database);
        await store.InitializeAsync();
        return store;
    }

    /// <summary>Runs constant test SQL (DDL or DML) on a raw connection.</summary>
    public static async Task ExecuteNonQueryAsync(this TempSqliteDatabase database, string sql)
    {
        await using var connection = database.OpenConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Runs constant test SQL with one bound <c>$key</c> parameter and returns the first column.</summary>
    public static async Task<object?> ExecuteScalarAsync(this TempSqliteDatabase database, string sql, string key)
    {
        await using var connection = database.OpenConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$key", key);
        return await command.ExecuteScalarAsync();
    }

    /// <summary>Inserts <c>processing_status</c> rows directly, bypassing the store.</summary>
    public static async Task SeedProcessingStatusAsync(
        this TempSqliteDatabase database, params (string Filename, int Processed)[] rows)
    {
        await using var context = database.CreateContext();
        foreach (var (filename, processed) in rows)
        {
            context.ProcessingStatus.Add(new ProcessingStatusEntity { Filename = filename, Processed = processed });
        }

        await context.SaveChangesAsync();
    }

    /// <summary>Inserts <c>song_artist_connections</c> rows directly as (file, rank, artist) with filler columns.</summary>
    public static async Task SeedConnectionsAsync(
        this TempSqliteDatabase database, params (string FilePath, int RankOrder, string ArtistName)[] rows)
    {
        await using var context = database.CreateContext();
        foreach (var (filePath, rankOrder, artistName) in rows)
        {
            context.SongArtistConnections.Add(new SongArtistConnectionEntity
            {
                Title = "t",
                FilePath = filePath,
                DirectoryPath = "/d",
                Album = "al",
                IsCollection = false,
                ArtistName = artistName,
                ArtistRankOrder = rankOrder,
                ArtistType = "primary",
            });
        }

        await context.SaveChangesAsync();
    }
}
