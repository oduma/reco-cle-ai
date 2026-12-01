using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations):
//   public static class AvoidedArtistsFilter
//   {
//       // Splits on '\r' and '\n', trims, drops empty lines, de-duplicates case-insensitively
//       // keeping the first-seen entry (and its casing) in first-seen order. null/"" -> empty list.
//       public static IReadOnlyList<AvoidedArtist> Parse(string? raw);
//
//       // Returns items whose selected artist does not match any avoided artist
//       // (AvoidedArtist.Matches semantics), preserving input order. Items with a null
//       // artist are kept. Empty avoided list -> all items.
//       // null items / artistSelector / avoided -> ArgumentNullException.
//       public static IReadOnlyList<T> Filter<T>(
//           IEnumerable<T> items, Func<T, string?> artistSelector, IReadOnlyCollection<AvoidedArtist> avoided);
//   }
public class AvoidedArtistsFilterTests
{
    private sealed record Suggestion(string Title, string? Artist);

    // ---------- Parse ----------

    [Fact]
    public void Parse_Null_ReturnsEmpty()
    {
        AvoidedArtistsFilter.Parse(null).Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\r\n")]
    [InlineData("\n  \n\t\n")]
    public void Parse_EmptyOrBlankLines_ReturnsEmpty(string raw)
    {
        AvoidedArtistsFilter.Parse(raw).Should().BeEmpty();
    }

    [Fact]
    public void Parse_SingleLine_ReturnsTrimmedArtist()
    {
        AvoidedArtistsFilter.Parse("  Radiohead  ").Select(a => a.Name)
            .Should().Equal("Radiohead");
    }

    [Fact]
    public void Parse_Lf_SplitsLines()
    {
        AvoidedArtistsFilter.Parse("Radiohead\nMuse\nBjörk").Select(a => a.Name)
            .Should().Equal("Radiohead", "Muse", "Björk");
    }

    [Fact]
    public void Parse_CrLf_SplitsLinesWithoutEmptyEntries()
    {
        AvoidedArtistsFilter.Parse("Radiohead\r\nMuse\r\nBjörk\r\n").Select(a => a.Name)
            .Should().Equal("Radiohead", "Muse", "Björk");
    }

    [Fact]
    public void Parse_Cr_SplitsLines()
    {
        AvoidedArtistsFilter.Parse("Radiohead\rMuse").Select(a => a.Name)
            .Should().Equal("Radiohead", "Muse");
    }

    [Fact]
    public void Parse_MixedSeparatorsAndPadding_TrimsAndDropsBlankLines()
    {
        AvoidedArtistsFilter.Parse("  Radiohead \r\n\r\n   \n\tMuse\t\r").Select(a => a.Name)
            .Should().Equal("Radiohead", "Muse");
    }

    [Fact]
    public void Parse_DuplicatesDifferingByCase_KeepsFirstSeenInOrder()
    {
        AvoidedArtistsFilter.Parse("Radiohead\nMuse\nRADIOHEAD\nmuse\nBjörk\n radiohead ").Select(a => a.Name)
            .Should().Equal("Radiohead", "Muse", "Björk");
    }

    // ---------- Filter ----------

    private static readonly Suggestion[] Items =
    [
        new("Creep", "Radiohead"),
        new("Hysteria", "Muse"),
        new("Unknown", null),
        new("Army of Me", "  björk "),
        new("Karma Police", "RADIOHEAD"),
        new("Hey Jude", "The Beatles"),
    ];

    [Fact]
    public void Filter_RemovesCaseInsensitiveAndPaddedMatches_PreservingOrder()
    {
        var avoided = AvoidedArtistsFilter.Parse("radiohead\nBjörk");

        var result = AvoidedArtistsFilter.Filter(Items, s => s.Artist, avoided);

        result.Select(s => s.Title).Should().Equal("Hysteria", "Unknown", "Hey Jude");
    }

    [Fact]
    public void Filter_KeepsItemsWithNullArtist()
    {
        var avoided = AvoidedArtistsFilter.Parse("Radiohead");

        var result = AvoidedArtistsFilter.Filter(Items, s => s.Artist, avoided);

        result.Should().Contain(s => s.Title == "Unknown" && s.Artist == null);
    }

    [Fact]
    public void Filter_EmptyAvoidedList_ReturnsAllItemsInOrder()
    {
        var result = AvoidedArtistsFilter.Filter(Items, s => s.Artist, Array.Empty<AvoidedArtist>());

        result.Should().Equal(Items);
    }

    [Fact]
    public void Filter_DoesNotRemovePartialNameMatches()
    {
        var avoided = new[] { AvoidedArtist.Create("Radio") };

        var result = AvoidedArtistsFilter.Filter(Items, s => s.Artist, avoided);

        result.Should().Equal(Items);
    }

    [Fact]
    public void Filter_EmptyItems_ReturnsEmpty()
    {
        var result = AvoidedArtistsFilter.Filter(
            Array.Empty<Suggestion>(), s => s.Artist, AvoidedArtistsFilter.Parse("Muse"));

        result.Should().BeEmpty();
    }

    [Fact]
    public void Filter_NullItems_ThrowsArgumentNullException()
    {
        Action act = () => AvoidedArtistsFilter.Filter<Suggestion>(null!, s => s.Artist, Array.Empty<AvoidedArtist>());

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Filter_NullSelector_ThrowsArgumentNullException()
    {
        Action act = () => AvoidedArtistsFilter.Filter(Items, null!, Array.Empty<AvoidedArtist>());

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Filter_NullAvoided_ThrowsArgumentNullException()
    {
        Action act = () => AvoidedArtistsFilter.Filter(Items, s => s.Artist, null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
