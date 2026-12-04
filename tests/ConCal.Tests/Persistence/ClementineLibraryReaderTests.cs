using ConCal.Domain;
using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.Data.Sqlite;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ClementineLibraryReaderTests : IDisposable
{
    private readonly FakeClementineDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private ClementineLibraryReader CreateReader() => new(FakeClementineDatabase.OptionsFor(_database.FilePath));

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new ClementineLibraryReader(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("options");
    }

    [Fact]
    public async Task ReadAllSongsAsync_EmptySongsTable_ReturnsEmptyList()
    {
        var songs = await CreateReader().ReadAllSongsAsync();

        songs.Should().BeEmpty();
    }

    [Fact]
    public async Task ReadAllSongsAsync_FullyTaggedRow_MapsAllSixColumns()
    {
        _database.AddSong("/m/a.mp3", "Title", "Artist", "Album Artist", "Album", "Composer");

        var songs = await CreateReader().ReadAllSongsAsync();

        songs.Should().ContainSingle()
            .Which.Should().Be(new ClementineSong("/m/a.mp3", "Title", "Artist", "Album Artist", "Album", "Composer"));
    }

    [Fact]
    public async Task ReadAllSongsAsync_MultipleRows_ReturnedOrderedByFilename()
    {
        _database.AddSong("c.mp3", "C", "x", "x", "x", "x");
        _database.AddSong("a.mp3", "A", "x", "x", "x", "x");
        _database.AddSong("b.mp3", "B", "x", "x", "x", "x");

        var songs = await CreateReader().ReadAllSongsAsync();

        songs.Select(s => s.Filename).Should().Equal("a.mp3", "b.mp3", "c.mp3");
        songs.Select(s => s.Title).Should().Equal("A", "B", "C");
    }

    [Theory]
    [InlineData("file:///music/a%20b.mp3")]
    [InlineData(@"C:\Music\x.flac")]
    [InlineData("  padded name.mp3  ")]
    [InlineData("Björk/Homogenic/01.flac")]
    public async Task ReadAllSongsAsync_Filename_PreservedVerbatim(string filename)
    {
        _database.AddSong(filename, "t", "a", "aa", "al", "c");

        var songs = await CreateReader().ReadAllSongsAsync();

        songs.Should().ContainSingle().Which.Filename.Should().Be(filename);
    }

    [Fact]
    public async Task ReadAllSongsAsync_OtherValues_NotTrimmedOrDecoded()
    {
        _database.AddSong("f.mp3", " Title ", "AC%2FDC", "  ", "Album\t", "Bach; Händel");

        var songs = await CreateReader().ReadAllSongsAsync();

        songs.Should().ContainSingle()
            .Which.Should().Be(new ClementineSong("f.mp3", " Title ", "AC%2FDC", "  ", "Album\t", "Bach; Händel"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task ReadAllSongsAsync_NullColumn_MapsToEmptyString(int nullColumn)
    {
        string?[] values = ["f.mp3", "t", "a", "aa", "al", "c"];
        values[nullColumn] = null;
        _database.AddSong(values[0], values[1], values[2], values[3], values[4], values[5]);

        var songs = await CreateReader().ReadAllSongsAsync();

        var song = songs.Should().ContainSingle().Subject;
        string[] actual = [song.Filename, song.Title, song.Artist, song.AlbumArtist, song.Album, song.Composer];
        string[] expected = values.Select(v => v ?? string.Empty).ToArray();
        actual.Should().Equal(expected);
    }

    [Fact]
    public async Task ReadAllSongsAsync_UntaggedRows_AreReturnedNotFiltered()
    {
        _database.AddSong(null, null, null, null, null, null);
        _database.AddSong("", "", "", "", "", "");

        var songs = await CreateReader().ReadAllSongsAsync();

        var empty = new ClementineSong("", "", "", "", "", "");
        songs.Should().HaveCount(2).And.AllBeEquivalentTo(empty);
    }

    [Fact]
    public async Task ReadAllSongsAsync_MissingFile_ThrowsFileNotFoundAndDoesNotCreateFile()
    {
        var missing = Path.Combine(_database.DirectoryPath, "missing.db");
        var reader = new ClementineLibraryReader(FakeClementineDatabase.OptionsFor(missing));

        var act = () => reader.ReadAllSongsAsync();

        var thrown = await act.Should().ThrowAsync<FileNotFoundException>()
            .WithMessage("*Clementine database file does not exist*");
        thrown.Which.FileName.Should().Be(missing);
        File.Exists(missing).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public async Task ReadAllSongsAsync_BlankPath_ThrowsInvalidOperationException(string path)
    {
        var reader = new ClementineLibraryReader(FakeClementineDatabase.OptionsFor(path));

        var act = () => reader.ReadAllSongsAsync();

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task ReadAllSongsAsync_PathWithSurroundingWhitespace_IsTrimmed()
    {
        _database.AddSong("a.mp3", "t", "a", "aa", "al", "c");
        var reader = new ClementineLibraryReader(FakeClementineDatabase.OptionsFor("  " + _database.FilePath + "  "));

        var songs = await reader.ReadAllSongsAsync();

        songs.Should().ContainSingle();
    }

    [Fact]
    public async Task ReadAllSongsAsync_PreCancelledToken_ThrowsOperationCanceledException()
    {
        _database.AddSong("a.mp3", "t", "a", "aa", "al", "c");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => CreateReader().ReadAllSongsAsync(cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void BuildConnectionString_IsReadOnlyUnpooledAndUsesPath()
    {
        var path = _database.FilePath;

        var builder = new SqliteConnectionStringBuilder(ClementineLibraryReader.BuildConnectionString(path));

        builder.Mode.Should().Be(SqliteOpenMode.ReadOnly);
        builder.Pooling.Should().BeFalse();
        builder.DataSource.Should().Be(path);
    }

    [Fact]
    public async Task ReadAllSongsAsync_ConnectionIsReadOnly_WritesAreRejected()
    {
        var builder = new SqliteConnectionStringBuilder(ClementineLibraryReader.BuildConnectionString(_database.FilePath));
        await using var connection = new SqliteConnection(builder.ToString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO songs (filename) VALUES ('x')";

        var act = () => command.ExecuteNonQueryAsync();

        await act.Should().ThrowAsync<SqliteException>();
    }
}
