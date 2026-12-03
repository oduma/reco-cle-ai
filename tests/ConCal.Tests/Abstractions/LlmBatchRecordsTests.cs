using ConCal.Abstractions;

namespace ConCal.Tests.Abstractions;

public sealed class LlmBatchRecordsTests
{
    private static readonly IReadOnlyList<string> ListA = ["A"];
    private static readonly IReadOnlyList<string> ListB = ["B"];

    // ---- CreditBatchItem ----

    [Fact]
    public void CreditBatchItem_Shape_IsFrozen()
    {
        RecordShape.AssertPositional(typeof(CreditBatchItem), (typeof(int), "Id"), (typeof(string), "RawCredit"));
    }

    [Fact]
    public void CreditBatchItem_ConstructionAndValueEquality()
    {
        var item = new CreditBatchItem(3, "A feat. B");

        item.Id.Should().Be(3);
        item.RawCredit.Should().Be("A feat. B");
        item.Should().Be(new CreditBatchItem(3, "A feat. B"));
        item.GetHashCode().Should().Be(new CreditBatchItem(3, "A feat. B").GetHashCode());
        item.Should().NotBe(new CreditBatchItem(4, "A feat. B"));
        item.Should().NotBe(new CreditBatchItem(3, "A feat. C"));
    }

    // ---- CreditBatchResultItem ----

    [Fact]
    public void CreditBatchResultItem_Shape_IsFrozen()
    {
        RecordShape.AssertPositional(
            typeof(CreditBatchResultItem),
            (typeof(int), "Id"),
            (typeof(IReadOnlyList<string>), "PrimaryArtists"),
            (typeof(IReadOnlyList<string>), "FeaturedArtists"));
    }

    [Fact]
    public void CreditBatchResultItem_ConstructionAndValueEquality()
    {
        var item = new CreditBatchResultItem(3, ListA, ListB);

        item.Id.Should().Be(3);
        item.PrimaryArtists.Should().BeSameAs(ListA);
        item.FeaturedArtists.Should().BeSameAs(ListB);
        item.Should().Be(new CreditBatchResultItem(3, ListA, ListB));
        item.GetHashCode().Should().Be(new CreditBatchResultItem(3, ListA, ListB).GetHashCode());
        item.Should().NotBe(new CreditBatchResultItem(4, ListA, ListB));
    }

    // ---- AlbumBatchItem ----

    [Fact]
    public void AlbumBatchItem_Shape_IsFrozen()
    {
        RecordShape.AssertPositional(typeof(AlbumBatchItem), (typeof(int), "Id"), (typeof(string), "RawAlbum"));
    }

    [Fact]
    public void AlbumBatchItem_ConstructionAndValueEquality()
    {
        var item = new AlbumBatchItem(7, "Late Night Tales");

        item.Id.Should().Be(7);
        item.RawAlbum.Should().Be("Late Night Tales");
        item.Should().Be(new AlbumBatchItem(7, "Late Night Tales"));
        item.GetHashCode().Should().Be(new AlbumBatchItem(7, "Late Night Tales").GetHashCode());
        item.Should().NotBe(new AlbumBatchItem(8, "Late Night Tales"));
        item.Should().NotBe(new AlbumBatchItem(7, "DJ-Kicks"));
    }

    // ---- AlbumBatchResultItem ----

    [Fact]
    public void AlbumBatchResultItem_Shape_IsFrozen()
    {
        RecordShape.AssertPositional(
            typeof(AlbumBatchResultItem),
            (typeof(int), "Id"),
            (typeof(IReadOnlyList<string>), "Curators"));
    }

    [Fact]
    public void AlbumBatchResultItem_ConstructionAndValueEquality()
    {
        var item = new AlbumBatchResultItem(7, ListA);

        item.Id.Should().Be(7);
        item.Curators.Should().BeSameAs(ListA);
        item.Should().Be(new AlbumBatchResultItem(7, ListA));
        item.GetHashCode().Should().Be(new AlbumBatchResultItem(7, ListA).GetHashCode());
        item.Should().NotBe(new AlbumBatchResultItem(8, ListA));
    }

    // ---- TitleBatchItem ----

    [Fact]
    public void TitleBatchItem_Shape_IsFrozen()
    {
        RecordShape.AssertPositional(
            typeof(TitleBatchItem),
            (typeof(int), "Id"),
            (typeof(IReadOnlyList<string>), "MainArtists"),
            (typeof(string), "Title"));
    }

    [Fact]
    public void TitleBatchItem_ConstructionAndValueEquality()
    {
        var item = new TitleBatchItem(2, ListA, "Song (B Remix)");

        item.Id.Should().Be(2);
        item.MainArtists.Should().BeSameAs(ListA);
        item.Title.Should().Be("Song (B Remix)");
        item.Should().Be(new TitleBatchItem(2, ListA, "Song (B Remix)"));
        item.GetHashCode().Should().Be(new TitleBatchItem(2, ListA, "Song (B Remix)").GetHashCode());
        item.Should().NotBe(new TitleBatchItem(5, ListA, "Song (B Remix)"));
        item.Should().NotBe(new TitleBatchItem(2, ListA, "Other Song"));
    }

    // ---- TitleBatchResultItem ----

    [Fact]
    public void TitleBatchResultItem_Shape_IsFrozen()
    {
        RecordShape.AssertPositional(
            typeof(TitleBatchResultItem),
            (typeof(int), "Id"),
            (typeof(IReadOnlyList<string>), "FeaturedArtists"),
            (typeof(IReadOnlyList<string>), "Remixers"));
    }

    [Fact]
    public void TitleBatchResultItem_ConstructionAndValueEquality()
    {
        var item = new TitleBatchResultItem(2, ListA, ListB);

        item.Id.Should().Be(2);
        item.FeaturedArtists.Should().BeSameAs(ListA);
        item.Remixers.Should().BeSameAs(ListB);
        item.Should().Be(new TitleBatchResultItem(2, ListA, ListB));
        item.GetHashCode().Should().Be(new TitleBatchResultItem(2, ListA, ListB).GetHashCode());
        item.Should().NotBe(new TitleBatchResultItem(9, ListA, ListB));
    }

    // ---- LlmBatchResult<TItem> ----

    [Fact]
    public void LlmBatchResult_IsPublicSealedGenericRecordWithFrozenShape()
    {
        var definition = typeof(LlmBatchResult<>);

        definition.IsGenericTypeDefinition.Should().BeTrue();
        definition.GetGenericArguments().Should().ContainSingle().Which.Name.Should().Be("TItem");

        RecordShape.AssertPositional(
            typeof(LlmBatchResult<CreditBatchResultItem>),
            (typeof(IReadOnlyList<CreditBatchResultItem>), "Items"),
            (typeof(int), "RetryCount"));
    }

    [Fact]
    public void LlmBatchResult_Construction_ExposesItemsAndRetryCount()
    {
        IReadOnlyList<AlbumBatchResultItem> items = [new(1, ListA), new(2, ListB)];

        var result = new LlmBatchResult<AlbumBatchResultItem>(items, 3);

        result.Items.Should().BeSameAs(items);
        result.RetryCount.Should().Be(3);
    }

    [Fact]
    public void LlmBatchResult_SameItemsAndRetryCount_AreEqual()
    {
        IReadOnlyList<TitleBatchResultItem> items = [new(1, ListA, ListB)];

        var a = new LlmBatchResult<TitleBatchResultItem>(items, 0);
        var b = new LlmBatchResult<TitleBatchResultItem>(items, 0);

        a.Should().Be(b);
        (a == b).Should().BeTrue();
        a.GetHashCode().Should().Be(b.GetHashCode());
        a.Should().NotBe(new LlmBatchResult<TitleBatchResultItem>(items, 1));
    }

    [Fact]
    public void LlmBatchResult_WorksWithArbitraryItemType()
    {
        var result = new LlmBatchResult<string>(["x", "y"], 0);

        result.Items.Should().Equal("x", "y");
        result.RetryCount.Should().Be(0);
    }
}
