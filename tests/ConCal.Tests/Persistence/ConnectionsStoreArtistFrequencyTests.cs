using ConCal.Tests.Persistence.TestSupport;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStoreArtistFrequencyTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task GetArtistNameFrequenciesAsync_EmptyTable_ReturnsEmptyDictionary()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var frequencies = await store.GetArtistNameFrequenciesAsync();

        frequencies.Should().BeEmpty();
    }

    [Fact]
    public async Task GetArtistNameFrequenciesAsync_CaseAndDiacriticVariants_AreSeparateKeysWithExactCounts()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedConnectionsAsync(
            ("1.mp3", 1, "Daft Punk"), ("2.mp3", 1, "Daft Punk"), ("3.mp3", 1, "Daft Punk"),
            ("4.mp3", 1, "daft punk"), ("5.mp3", 1, "daft punk"),
            ("6.mp3", 1, "DAFT PUNK"),
            ("7.mp3", 1, "Björk"), ("7.mp3", 2, "Bjork"), ("8.mp3", 1, "Björk"));

        var frequencies = await store.GetArtistNameFrequenciesAsync();

        frequencies.Should().BeEquivalentTo(new Dictionary<string, int>
        {
            ["Daft Punk"] = 3,
            ["daft punk"] = 2,
            ["DAFT PUNK"] = 1,
            ["Björk"] = 2,
            ["Bjork"] = 1,
        });
        frequencies.ContainsKey("dAfT pUnK").Should().BeFalse();
    }
}
