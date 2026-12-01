// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #53, Epic #3 FR-4.4 / AC-10) - ClementineLibraryGateway : IClementineLibraryGateway.
//
//   * reads CLEMENTINE_DB_PATH via IAppSettingsReader (fallback "") on every call
//   * the external Clementine SQLite file (not AppDbContext) is opened with SqliteOpenMode.ReadOnly
//   * blank or missing path → FileNotFoundException (nothing cached)
//   * duration column detected via pragma_table_info('songs'): lengthnanosec (preferred), length, or none;
//     positive nanoseconds → seconds, otherwise null
//   * rows with a blank (NULL, empty or whitespace) title or artist are skipped
//   * the inventory is cached by the Singleton ClementineInventoryCache, keyed by DB path
// ─────────────────────────────────────────────────────────────────────────────

using Microsoft.Data.Sqlite;
using Reco.Domain.LibraryIntegration;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class ClementineLibraryGatewayTests : IDisposable
{
    private readonly List<string> _files = [];
    private readonly ClementineInventoryCache _cache = new();
    private readonly CapturingLogger<ClementineLibraryGateway> _logger = new();
    private readonly FakeSettingsReader _settings = new();

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (var file in _files)
        {
            File.Delete(file);
        }
    }

    private ClementineLibraryGateway CreateSut() => new(_cache, _settings, _logger);

    private string NewDatabase(string songsColumns, params string[] inserts)
    {
        var path = Path.Combine(Path.GetTempPath(), $"reco-clementine-{Guid.NewGuid():N}.db");
        _files.Add(path);
        Execute(path, [$"CREATE TABLE songs ({songsColumns});", .. inserts]);
        return path;
    }

    private static void Execute(string path, IEnumerable<string> statements)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        foreach (var sql in statements)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }
    }

    private ClementineLibraryGatewayTests UsePath(string path)
    {
        _settings.Set(AppSettingKeys.ClementineDbPath, path);
        return this;
    }

    // ── duration schemas ─────────────────────────────────────────────────────

    [Fact]
    public async Task LengthNanosecColumn_IsPreferred_AndConvertedToSeconds()
    {
        UsePath(NewDatabase(
            "title TEXT, artist TEXT, album TEXT, filename TEXT, length INTEGER, lengthnanosec INTEGER",
            "INSERT INTO songs VALUES ('Pink Moon', 'Nick Drake', 'Pink Moon', 'file:///music/pink.mp3', 999, 125500000000);"));

        var tracks = await CreateSut().LoadInventoryAsync();

        tracks.Should().Equal(LocalTrackRecord.Create(
            TrackIdentity.Create("Pink Moon", "Nick Drake", "Pink Moon"), "file:///music/pink.mp3", 125.5));
        _logger.AllText.Should().Contain("lengthnanosec");
    }

    [Fact]
    public async Task LengthColumn_IsUsed_WhenLengthNanosecIsAbsent()
    {
        UsePath(NewDatabase(
            "title TEXT, artist TEXT, album TEXT, filename TEXT, length INTEGER",
            "INSERT INTO songs VALUES ('Hey Jude', 'The Beatles', NULL, NULL, 240000000000);"));

        var tracks = await CreateSut().LoadInventoryAsync();

        tracks.Should().Equal(LocalTrackRecord.Create(TrackIdentity.Create("Hey Jude", "The Beatles"), null, 240));
    }

    [Fact]
    public async Task NoDurationColumn_YieldsNullDurations()
    {
        UsePath(NewDatabase(
            "title TEXT, artist TEXT, album TEXT, filename TEXT",
            "INSERT INTO songs VALUES ('Hey Jude', 'The Beatles', 'Past Masters', '');"));

        var tracks = await CreateSut().LoadInventoryAsync();

        tracks.Should().Equal(LocalTrackRecord.Create(TrackIdentity.Create("Hey Jude", "The Beatles", "Past Masters"), null, null));
        _logger.AllText.Should().Contain("(none)");
    }

    [Fact]
    public async Task NonPositiveOrNullLength_YieldsNullDuration()
    {
        UsePath(NewDatabase(
            "title TEXT, artist TEXT, album TEXT, filename TEXT, lengthnanosec INTEGER",
            "INSERT INTO songs VALUES ('Zero', 'A', NULL, NULL, 0);",
            "INSERT INTO songs VALUES ('Negative', 'A', NULL, NULL, -1);",
            "INSERT INTO songs VALUES ('Unknown', 'A', NULL, NULL, NULL);"));

        var tracks = await CreateSut().LoadInventoryAsync();

        tracks.Select(t => t.Track.Title).Should().BeEquivalentTo("Zero", "Negative", "Unknown");
        tracks.Should().OnlyContain(t => t.DurationSeconds == null);
    }

    [Fact]
    public async Task BlankTitleOrArtistRows_AreSkipped()
    {
        UsePath(NewDatabase(
            "title TEXT, artist TEXT, album TEXT, filename TEXT",
            "INSERT INTO songs VALUES (NULL, 'Artist', NULL, NULL);",
            "INSERT INTO songs VALUES ('', 'Artist', NULL, NULL);",
            "INSERT INTO songs VALUES ('   ', 'Artist', NULL, NULL);",
            "INSERT INTO songs VALUES ('Title', NULL, NULL, NULL);",
            "INSERT INTO songs VALUES ('Title', '', NULL, NULL);",
            "INSERT INTO songs VALUES ('Title', '  ', NULL, NULL);",
            "INSERT INTO songs VALUES (' Kept ', ' Artist ', '  ', '/music/kept.flac');"));

        var tracks = await CreateSut().LoadInventoryAsync();

        tracks.Should().Equal(LocalTrackRecord.Create(TrackIdentity.Create("Kept", "Artist"), "/music/kept.flac", null));
    }

    // ── read-only access ─────────────────────────────────────────────────────

    [Fact]
    public async Task Connection_IsReadOnly_SoAWriteAttemptFails()
    {
        var path = NewDatabase("title TEXT, artist TEXT, album TEXT, filename TEXT");

        var builder = new SqliteConnectionStringBuilder(ClementineLibraryGateway.BuildConnectionString(path));
        builder.Mode.Should().Be(SqliteOpenMode.ReadOnly);
        builder.DataSource.Should().Be(path);

        await using var connection = new SqliteConnection(builder.ToString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO songs VALUES ('t', 'a', NULL, NULL);";
        var write = () => command.ExecuteNonQueryAsync();

        (await write.Should().ThrowAsync<SqliteException>()).Which.SqliteErrorCode.Should().Be(8, "SQLITE_READONLY");
    }

    [Fact]
    public async Task Loading_DoesNotModifyTheLibraryFile()
    {
        var path = NewDatabase(
            "title TEXT, artist TEXT, album TEXT, filename TEXT",
            "INSERT INTO songs VALUES ('T', 'A', NULL, NULL);");
        var before = await File.ReadAllBytesAsync(path);
        UsePath(path);

        await CreateSut().LoadInventoryAsync();

        SqliteConnection.ClearAllPools();
        (await File.ReadAllBytesAsync(path)).Should().Equal(before);
    }

    // ── missing library ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankPath_ThrowsFileNotFound(string? blank)
    {
        if (blank is not null)
        {
            UsePath(blank);
        }

        var act = () => CreateSut().LoadInventoryAsync();

        await act.Should().ThrowAsync<FileNotFoundException>();
        _settings.StringReads.Should().Contain((AppSettingKeys.ClementineDbPath, string.Empty));
    }

    [Fact]
    public async Task MissingFile_ThrowsFileNotFound_WithThePath_AndCachesNothing()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"reco-clementine-missing-{Guid.NewGuid():N}.db");
        UsePath(missing);

        var act = () => CreateSut().LoadInventoryAsync();

        (await act.Should().ThrowAsync<FileNotFoundException>()).Which.FileName.Should().Be(missing);
        File.Exists(missing).Should().BeFalse("read-only mode never creates the file");
        _logger.AllText.Should().Contain(missing);

        _files.Add(missing);
        Execute(missing, ["CREATE TABLE songs (title TEXT, artist TEXT, album TEXT, filename TEXT);", "INSERT INTO songs VALUES ('T', 'A', NULL, NULL);"]);
        (await CreateSut().LoadInventoryAsync()).Should().ContainSingle("the failure was not cached");
    }

    // ── caching ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Inventory_IsCachedPerPath_AcrossScopedGatewayInstances()
    {
        var path = NewDatabase(
            "title TEXT, artist TEXT, album TEXT, filename TEXT",
            "INSERT INTO songs VALUES ('One', 'A', NULL, NULL);");
        UsePath(path);

        var first = await CreateSut().LoadInventoryAsync();
        Execute(path, ["INSERT INTO songs VALUES ('Two', 'A', NULL, NULL);"]);
        var second = await CreateSut().LoadInventoryAsync();

        second.Should().BeSameAs(first);
        second.Should().ContainSingle();
    }

    [Fact]
    public async Task PathChange_InvalidatesTheCache()
    {
        var pathA = NewDatabase("title TEXT, artist TEXT, album TEXT, filename TEXT", "INSERT INTO songs VALUES ('A1', 'A', NULL, NULL);");
        var pathB = NewDatabase("title TEXT, artist TEXT, album TEXT, filename TEXT", "INSERT INTO songs VALUES ('B1', 'B', NULL, NULL);");

        var fromA = await UsePath(pathA).CreateSut().LoadInventoryAsync();
        var fromB = await UsePath(pathB).CreateSut().LoadInventoryAsync();
        Execute(pathA, ["INSERT INTO songs VALUES ('A2', 'A', NULL, NULL);"]);
        var backToA = await UsePath(pathA).CreateSut().LoadInventoryAsync();

        fromA.Select(t => t.Track.Title).Should().Equal("A1");
        fromB.Select(t => t.Track.Title).Should().Equal("B1");
        backToA.Select(t => t.Track.Title).Should().Equal("A1", "A2");
    }

    [Fact]
    public async Task ConcurrentFirstLoads_ShareOneInventory()
    {
        UsePath(NewDatabase(
            "title TEXT, artist TEXT, album TEXT, filename TEXT",
            "INSERT INTO songs VALUES ('T', 'A', NULL, NULL);"));

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => CreateSut().LoadInventoryAsync())));

        results.Should().OnlyContain(r => ReferenceEquals(r, results[0]));
    }

    [Fact]
    public async Task Cancellation_Propagates()
    {
        UsePath(NewDatabase("title TEXT, artist TEXT, album TEXT, filename TEXT"));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => CreateSut().LoadInventoryAsync(cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
