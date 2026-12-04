using ConCal.Persistence;
using ConCal.Persistence.Entities;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConCalDbContextModelTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public void Model_HasNoPendingChangesAgainstTheMigrationSnapshot()
    {
        using var context = _database.CreateContext();

        context.Database.HasPendingModelChanges().Should().BeFalse();
    }

    [Fact]
    public void Model_MapsExactlyTheFourEntitiesToTheirSnakeCaseTables()
    {
        using var context = _database.CreateContext();

        context.Model.GetEntityTypes()
            .Select(e => (e.ClrType, Table: e.GetTableName()))
            .Should().BeEquivalentTo(new[]
            {
                (typeof(ProcessingStatusEntity), (string?)"processing_status"),
                (typeof(CreditDecompositionCacheEntity), (string?)"credit_decomposition_cache"),
                (typeof(AlbumCuratorCacheEntity), (string?)"album_curator_cache"),
                (typeof(SongArtistConnectionEntity), (string?)"song_artist_connections"),
            });
    }

    [Fact]
    public void Model_ProcessingStatusKeyIsNeverGenerated()
    {
        using var context = _database.CreateContext();

        var key = context.Model.FindEntityType(typeof(ProcessingStatusEntity))!.FindPrimaryKey()!;

        key.Properties.Should().ContainSingle()
            .Which.ValueGenerated.Should().Be(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never);
    }

    [Fact]
    public void DbSets_ExposeEveryTable()
    {
        using var context = _database.CreateContext();

        context.ProcessingStatus.EntityType.ClrType.Should().Be<ProcessingStatusEntity>();
        context.CreditDecompositionCache.EntityType.ClrType.Should().Be<CreditDecompositionCacheEntity>();
        context.AlbumCuratorCache.EntityType.ClrType.Should().Be<AlbumCuratorCacheEntity>();
        context.SongArtistConnections.EntityType.ClrType.Should().Be<SongArtistConnectionEntity>();
    }

    [Fact]
    public async Task ProcessingStatus_RoundTripsThroughTheStore()
    {
        await _database.MigrateAsync();
        await using (var write = _database.CreateContext())
        {
            write.ProcessingStatus.Add(new ProcessingStatusEntity { Filename = "/music/a.mp3", Processed = 1 });
            await write.SaveChangesAsync();
        }

        await using var read = _database.CreateContext();
        var row = await read.ProcessingStatus.SingleAsync();

        row.Filename.Should().Be("/music/a.mp3");
        row.Processed.Should().Be(1);
    }

    [Fact]
    public async Task CreditDecompositionCache_RoundTripsThroughTheStore()
    {
        await _database.MigrateAsync();
        await using (var write = _database.CreateContext())
        {
            write.CreditDecompositionCache.Add(new CreditDecompositionCacheEntity
            {
                CreditKey = "a feat b",
                RawCredit = "A feat. B",
                PrimaryArtistsJson = "[\"A\"]",
                FeaturedArtistsJson = "[\"B\"]",
            });
            await write.SaveChangesAsync();
        }

        await using var read = _database.CreateContext();
        var row = await read.CreditDecompositionCache.SingleAsync();

        row.CreditKey.Should().Be("a feat b");
        row.RawCredit.Should().Be("A feat. B");
        row.PrimaryArtistsJson.Should().Be("[\"A\"]");
        row.FeaturedArtistsJson.Should().Be("[\"B\"]");
    }

    [Fact]
    public async Task AlbumCuratorCache_RoundTripsThroughTheStore()
    {
        await _database.MigrateAsync();
        await using (var write = _database.CreateContext())
        {
            write.AlbumCuratorCache.Add(new AlbumCuratorCacheEntity
            {
                AlbumKey = "dj kicks",
                RawAlbum = "DJ-Kicks",
                CuratorsJson = "[\"Someone\"]",
            });
            await write.SaveChangesAsync();
        }

        await using var read = _database.CreateContext();
        var row = await read.AlbumCuratorCache.SingleAsync();

        row.AlbumKey.Should().Be("dj kicks");
        row.RawAlbum.Should().Be("DJ-Kicks");
        row.CuratorsJson.Should().Be("[\"Someone\"]");
    }

    [Fact]
    public async Task SongArtistConnections_RoundTripsThroughTheStore()
    {
        await _database.MigrateAsync();
        await using (var write = _database.CreateContext())
        {
            write.SongArtistConnections.Add(new SongArtistConnectionEntity
            {
                Title = "Song",
                FilePath = "/music/Album/01 Song.mp3",
                DirectoryPath = "/music/Album",
                Album = "Album",
                IsCollection = true,
                ArtistName = "Artist",
                ArtistRankOrder = 2,
                ArtistType = "featured artist",
            });
            await write.SaveChangesAsync();
        }

        await using var read = _database.CreateContext();
        var row = await read.SongArtistConnections.SingleAsync();

        row.Title.Should().Be("Song");
        row.FilePath.Should().Be("/music/Album/01 Song.mp3");
        row.DirectoryPath.Should().Be("/music/Album");
        row.Album.Should().Be("Album");
        row.IsCollection.Should().BeTrue();
        row.ArtistName.Should().Be("Artist");
        row.ArtistRankOrder.Should().Be(2);
        row.ArtistType.Should().Be("featured artist");
    }

    [Fact]
    public async Task SongArtistConnections_RejectsDuplicateCompositeKeyAtTheStore()
    {
        await _database.MigrateAsync();
        await using var context = _database.CreateContext();

        context.SongArtistConnections.Add(NewConnection("/m/x.mp3", 1, "A"));
        context.SongArtistConnections.Add(NewConnection("/m/x.mp3", 2, "B"));
        await context.SaveChangesAsync();

        await using var other = _database.CreateContext();
        other.SongArtistConnections.Add(NewConnection("/m/x.mp3", 1, "C"));
        var act = () => other.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public void NewEntities_DefaultTextPropertiesToEmpty()
    {
        new ProcessingStatusEntity().Filename.Should().BeEmpty();
        new CreditDecompositionCacheEntity().CreditKey.Should().BeEmpty();
        new AlbumCuratorCacheEntity().AlbumKey.Should().BeEmpty();
        new SongArtistConnectionEntity().ArtistType.Should().BeEmpty();
    }

    private static SongArtistConnectionEntity NewConnection(string filePath, int rank, string artist) => new()
    {
        Title = "T",
        FilePath = filePath,
        DirectoryPath = "/m",
        Album = "Al",
        IsCollection = false,
        ArtistName = artist,
        ArtistRankOrder = rank,
        ArtistType = "main artist",
    };
}
