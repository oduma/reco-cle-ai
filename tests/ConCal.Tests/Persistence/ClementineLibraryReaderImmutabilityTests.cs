using System.Security.Cryptography;
using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;

namespace ConCal.Tests.Persistence;

/// <summary>AC-3: reading the Clementine library must leave the database file byte-for-byte untouched.</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class ClementineLibraryReaderImmutabilityTests : IDisposable
{
    private readonly FakeClementineDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task ReadAllSongsAsync_LeavesHashTimestampAndSidecarsUnchanged()
    {
        _database.AddSong("b.mp3", "B", "Artist", "Album Artist", "Album", "Composer");
        _database.AddSong("a.mp3", null, null, null, null, null);
        var path = _database.FilePath;
        var hashBefore = await HashAsync(path);
        var writeTimeBefore = File.GetLastWriteTimeUtc(path);
        var reader = new ClementineLibraryReader(FakeClementineDatabase.OptionsFor(path));

        var songs = await reader.ReadAllSongsAsync();

        songs.Should().HaveCount(2);
        (await HashAsync(path)).Should().Equal(hashBefore);
        File.GetLastWriteTimeUtc(path).Should().Be(writeTimeBefore);
        File.Exists(path + "-wal").Should().BeFalse();
        File.Exists(path + "-shm").Should().BeFalse();
        File.Exists(path + "-journal").Should().BeFalse();
    }

    private static async Task<byte[]> HashAsync(string path)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return await SHA256.HashDataAsync(stream);
    }
}
