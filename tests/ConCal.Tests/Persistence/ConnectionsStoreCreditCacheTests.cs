using ConCal.Domain;
using ConCal.Persistence;
using ConCal.Tests.Persistence.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace ConCal.Tests.Persistence;

[Collection(SqliteTestCollection.Name)]
public sealed class ConnectionsStoreCreditCacheTests : IDisposable
{
    private const string SelectPrimaryJson =
        "SELECT primary_artists_json FROM credit_decomposition_cache WHERE credit_key = $key;";

    private const string SelectFeaturedJson =
        "SELECT featured_artists_json FROM credit_decomposition_cache WHERE credit_key = $key;";

    private const string SelectRawCredit =
        "SELECT raw_credit FROM credit_decomposition_cache WHERE credit_key = $key;";

    private readonly TempSqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private static CreditDecomposition Credit(string key, string raw, string[] primary, string[] featured) =>
        new(key, raw, primary, featured);

    [Fact]
    public async Task Upsert_ThenLookup_RoundTripsUnicodeAndPreservesOrder()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        var credit = Credit("björk feat. sigur rós", "Björk feat. Sigur Rós", ["Björk", "坂本龍一"], ["Sigur Rós"]);

        await store.UpsertCreditDecompositionsAsync([credit]);
        var cached = await store.GetCachedCreditsAsync([credit.CreditKey]);

        var result = cached[credit.CreditKey];
        result.CreditKey.Should().Be(credit.CreditKey);
        result.RawCredit.Should().Be("Björk feat. Sigur Rós");
        result.PrimaryArtists.Should().Equal("Björk", "坂本龍一");
        result.FeaturedArtists.Should().Equal("Sigur Rós");
        (await _database.ExecuteScalarAsync(SelectPrimaryJson, credit.CreditKey))
            .Should().Be("[\"Björk\",\"坂本龍一\"]");
    }

    [Fact]
    public async Task Upsert_EmptyArtistLists_AreStoredAsEmptyJsonArrays()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        await store.UpsertCreditDecompositionsAsync([Credit("k", "K", [], [])]);

        (await _database.ExecuteScalarAsync(SelectPrimaryJson, "k")).Should().Be("[]");
        (await _database.ExecuteScalarAsync(SelectFeaturedJson, "k")).Should().Be("[]");
        var cached = await store.GetCachedCreditsAsync(["k"]);
        cached["k"].PrimaryArtists.Should().BeEmpty();
        cached["k"].FeaturedArtists.Should().BeEmpty();
    }

    [Fact]
    public async Task Lookup_MissingAndDuplicateKeys_ReturnsOnlyStoredKeysOnce()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await store.UpsertCreditDecompositionsAsync([Credit("a", "A", ["A"], [])]);

        var cached = await store.GetCachedCreditsAsync(["a", "a", "missing"]);

        cached.Keys.Should().Equal("a");
    }

    [Fact]
    public async Task Lookup_IsOrdinal()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await store.UpsertCreditDecompositionsAsync([Credit("abc", "abc", ["x"], [])]);

        var cached = await store.GetCachedCreditsAsync(["ABC"]);

        cached.Should().BeEmpty();
        (await store.GetCachedCreditsAsync(["abc"])).ContainsKey("ABC").Should().BeFalse();
    }

    [Fact]
    public async Task Upsert_ExistingKey_UpdatesRawTextAndJsonWithoutAddingRows()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await store.UpsertCreditDecompositionsAsync([Credit("k", "Old", ["Old A"], ["Old F"])]);

        await store.UpsertCreditDecompositionsAsync([Credit("k", "New", ["New A", "New B"], [])]);

        (await CountRowsAsync()).Should().Be(1);
        (await _database.ExecuteScalarAsync(SelectRawCredit, "k")).Should().Be("New");
        (await _database.ExecuteScalarAsync(SelectPrimaryJson, "k")).Should().Be("[\"New A\",\"New B\"]");
        (await _database.ExecuteScalarAsync(SelectFeaturedJson, "k")).Should().Be("[]");
    }

    [Fact]
    public async Task Upsert_IntraBatchDuplicateKeys_LastOneWins()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        await store.UpsertCreditDecompositionsAsync(
            [Credit("k", "First", ["1"], []), Credit("other", "O", [], []), Credit("k", "Last", ["2"], [])]);

        (await CountRowsAsync()).Should().Be(2);
        var cached = await store.GetCachedCreditsAsync(["k"]);
        cached["k"].RawCredit.Should().Be("Last");
        cached["k"].PrimaryArtists.Should().Equal("2");
    }

    [Fact]
    public async Task Upsert_SameBatchTwice_IsIdempotent()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        CreditDecomposition[] batch = [Credit("a", "A", ["A"], ["F"]), Credit("b", "B", ["B"], [])];

        await store.UpsertCreditDecompositionsAsync(batch);
        await store.UpsertCreditDecompositionsAsync(batch);

        (await CountRowsAsync()).Should().Be(2);
        (await store.GetCachedCreditsAsync(["a", "b"])).Should().HaveCount(2);
    }

    [Fact]
    public async Task Upsert_1500Keys_ThenLookupInOneCall_ReturnsAll()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        var credits = Enumerable.Range(0, 1500)
            .Select(i => Credit($"credit-{i:D4}", $"Credit {i}", [$"Artist {i}"], []))
            .ToArray();
        await store.UpsertCreditDecompositionsAsync(credits[..700]);

        await store.UpsertCreditDecompositionsAsync(credits);
        var cached = await store.GetCachedCreditsAsync(credits.Select(c => c.CreditKey).ToArray());

        cached.Should().HaveCount(1500);
        cached["credit-1499"].PrimaryArtists.Should().Equal("Artist 1499");
        (await CountRowsAsync()).Should().Be(1500);
    }

    [Fact]
    public async Task Lookup_CorruptStoredJson_ThrowsInvalidOperationException()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await _database.ExecuteNonQueryAsync(
            "INSERT INTO credit_decomposition_cache (credit_key, raw_credit, primary_artists_json, featured_artists_json) " +
            "VALUES ('bad', 'Bad', 'null', '[]');");

        var act = () => store.GetCachedCreditsAsync(["bad"]);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Lookup_EmptyKeys_ReturnsEmptyWithoutCreatingAContext()
    {
        var factory = Substitute.For<IDbContextFactory<ConCalDbContext>>();
        var store = new ConnectionsStore(factory, ConnectionsStoreTestFactory.OptionsFor(_database.FilePath));

        var cached = await store.GetCachedCreditsAsync([]);

        cached.Should().BeEmpty();
        factory.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Upsert_EmptyCollection_IsNoOpWithoutCreatingAContext()
    {
        var factory = Substitute.For<IDbContextFactory<ConCalDbContext>>();
        var store = new ConnectionsStore(factory, ConnectionsStoreTestFactory.OptionsFor(_database.FilePath));

        await store.UpsertCreditDecompositionsAsync([]);

        factory.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Upsert_EmptyCollection_LeavesDatabaseUntouched()
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);
        await store.UpsertCreditDecompositionsAsync([Credit("k", "K", ["A"], [])]);

        await store.UpsertCreditDecompositionsAsync([]);

        (await CountRowsAsync()).Should().Be(1);
        (await _database.ExecuteScalarAsync(SelectRawCredit, "k")).Should().Be("K");
    }

    [Fact]
    public async Task Lookup_NullCollection_ThrowsArgumentNullException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.GetCachedCreditsAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("creditKeys");
    }

    [Fact]
    public async Task Lookup_NullKey_ThrowsArgumentException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.GetCachedCreditsAsync(["a", null!]);

        (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("creditKeys");
    }

    [Fact]
    public async Task Upsert_NullCollection_ThrowsArgumentNullException()
    {
        var store = ConnectionsStoreTestFactory.Create(_database);

        var act = () => store.UpsertCreditDecompositionsAsync(null!);

        (await act.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("decompositions");
    }

    public static TheoryData<string, CreditDecomposition?> InvalidCredits => new()
    {
        { "null element", null },
        { "null key", new CreditDecomposition(null!, "R", [], []) },
        { "null raw credit", new CreditDecomposition("k", null!, [], []) },
        { "null primary list", new CreditDecomposition("k", "R", null!, []) },
        { "null featured list", new CreditDecomposition("k", "R", [], null!) },
        { "null primary artist", new CreditDecomposition("k", "R", ["A", null!], []) },
        { "null featured artist", new CreditDecomposition("k", "R", [], [null!]) },
    };

    [Theory]
    [MemberData(nameof(InvalidCredits))]
    public async Task Upsert_InvalidElement_ThrowsArgumentExceptionAndWritesNothing(
        string because, CreditDecomposition? invalid)
    {
        var store = await ConnectionsStoreTestFactory.CreateInitializedAsync(_database);

        var act = () => store.UpsertCreditDecompositionsAsync([Credit("valid", "V", ["V"], []), invalid!]);

        (await act.Should().ThrowAsync<ArgumentException>(because)).WithParameterName("decompositions");
        (await CountRowsAsync()).Should().Be(0);
    }

    private async Task<int> CountRowsAsync()
    {
        await using var context = _database.CreateContext();
        return await context.CreditDecompositionCache.CountAsync();
    }
}
