using ConCal.Configuration;
using ConCal.Domain;
using ConCal.Tests.Persistence.TestSupport;

namespace ConCal.Tests.Persistence;

/// <summary>AC-9: frequencies from the store, normalized by the Phase 1 domain, renamed back into the store.</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class PersistencePass2RoundTripTests : IDisposable
{
    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Pass2_ConsolidatesVariants_AndSecondRunIsANoOp()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.SeedConnectionsAsync(
            ("1.mp3", 1, "Daft Punk"), ("2.mp3", 1, "Daft Punk"), ("3.mp3", 1, "Daft Punk"),
            ("4.mp3", 1, "daft punk"), ("5.mp3", 1, "DAFT  PUNK"),
            ("6.mp3", 1, "Björk"), ("7.mp3", 1, "Bjork"), ("8.mp3", 1, "Björk"),
            ("9.mp3", 1, "Sigur Rós"));
        var distinctBefore = (await store.GetSummaryAsync()).DistinctArtists;

        var first = ArtistNameNormalizer.Normalize(await store.GetArtistNameFrequenciesAsync(), new NormalizationOptions());
        var updated = await store.ApplyArtistRenamesAsync(first.RenameMap);

        distinctBefore.Should().Be(6);
        first.RenameMap.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["daft punk"] = "Daft Punk",
            ["DAFT  PUNK"] = "Daft Punk",
            ["Bjork"] = "Björk",
        });
        updated.Should().Be(3);
        var summary = await store.GetSummaryAsync();
        summary.DistinctArtists.Should().Be(3).And.BeLessThan(distinctBefore);
        summary.TotalConnections.Should().Be(9);
        (await store.GetArtistNameFrequenciesAsync()).Should().BeEquivalentTo(
            new Dictionary<string, int> { ["Daft Punk"] = 5, ["Björk"] = 3, ["Sigur Rós"] = 1 });

        var second = ArtistNameNormalizer.Normalize(await store.GetArtistNameFrequenciesAsync(), new NormalizationOptions());
        var secondUpdated = await store.ApplyArtistRenamesAsync(second.RenameMap);

        second.RenameMap.Should().BeEmpty();
        second.RenamedVariants.Should().Be(0);
        secondUpdated.Should().Be(0);
        (await store.GetSummaryAsync()).Should().Be(summary);
    }
}
