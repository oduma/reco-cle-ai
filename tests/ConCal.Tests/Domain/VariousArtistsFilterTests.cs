using ConCal.Configuration;
using ConCal.Domain;

namespace ConCal.Tests.Domain;

/// <summary>
/// Epic #94 FR-7 / Sub-Issue #104: the "Various Artists" album-artist filter. Pure domain code,
/// exercised directly without mocks.
/// </summary>
public sealed class VariousArtistsFilterTests
{
    private static readonly IReadOnlyList<string> DefaultList =
        ["VA", "V.A.", "Various", "Various Artists", "Various Artist", "Compilation"];

    [Fact]
    public void DefaultList_MatchesConfiguredFilteringDefault()
    {
        new FilteringOptions().VariousArtistsIgnoreList.Should().Equal(DefaultList);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("\t\r\n")]
    public void ShouldIgnore_NullOrWhitespaceAlbumArtist_ReturnsTrue(string? albumArtist)
    {
        VariousArtistsFilter.ShouldIgnore(albumArtist, DefaultList).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ShouldIgnore_NullOrWhitespaceAlbumArtist_ReturnsTrueEvenWithEmptyList(string? albumArtist)
    {
        VariousArtistsFilter.ShouldIgnore(albumArtist, []).Should().BeTrue();
    }

    [Theory]
    [InlineData(" various artists ")]
    [InlineData("VARIOUS ARTISTS")]
    [InlineData("Various Artists")]
    [InlineData("v.a.")]
    [InlineData("V.A.")]
    [InlineData("va")]
    [InlineData("Various")]
    [InlineData("various artist")]
    [InlineData("  compilation\t")]
    public void ShouldIgnore_AlbumArtistMatchingDefaultEntry_CaseAndTrimInsensitive_ReturnsTrue(string albumArtist)
    {
        VariousArtistsFilter.ShouldIgnore(albumArtist, DefaultList).Should().BeTrue();
    }

    [Theory]
    [InlineData("Various Artists Band")]
    [InlineData("The Various")]
    [InlineData("V.A")]
    [InlineData("Daft Punk")]
    [InlineData("Compilations")]
    public void ShouldIgnore_AlbumArtistNotExactlyMatchingAnyEntry_ReturnsFalse(string albumArtist)
    {
        VariousArtistsFilter.ShouldIgnore(albumArtist, DefaultList).Should().BeFalse();
    }

    [Fact]
    public void ShouldIgnore_ListEntriesArePaddedWithWhitespace_EntriesAreTrimmedBeforeComparison()
    {
        VariousArtistsFilter.ShouldIgnore("Various", ["  various\t"]).Should().BeTrue();
    }

    [Fact]
    public void ShouldIgnore_ListContainsOnlyNullOrWhitespaceEntries_EntriesAreSkippedAndReturnsFalse()
    {
        VariousArtistsFilter.ShouldIgnore("X", ["", null!, "  "]).Should().BeFalse();
    }

    [Fact]
    public void ShouldIgnore_ListMixesBlankEntriesWithAMatch_StillReturnsTrue()
    {
        VariousArtistsFilter.ShouldIgnore("x", ["", null!, "  ", " X "]).Should().BeTrue();
    }

    [Fact]
    public void ShouldIgnore_EmptyList_ReturnsFalseForNonBlankAlbumArtist()
    {
        VariousArtistsFilter.ShouldIgnore("X", []).Should().BeFalse();
    }

    [Fact]
    public void ShouldIgnore_AcceptsAnyEnumerableIgnoreList()
    {
        IEnumerable<string> lazy = DefaultList.Where(_ => true);

        VariousArtistsFilter.ShouldIgnore("various", lazy).Should().BeTrue();
    }

    [Fact]
    public void ShouldIgnore_NullIgnoreList_ThrowsArgumentNullException()
    {
        var act = () => VariousArtistsFilter.ShouldIgnore("X", null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("ignoreList");
    }

    [Fact]
    public void ShouldIgnore_NullIgnoreListAndNullAlbumArtist_StillThrowsArgumentNullException()
    {
        var act = () => VariousArtistsFilter.ShouldIgnore(null, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("ignoreList");
    }
}
