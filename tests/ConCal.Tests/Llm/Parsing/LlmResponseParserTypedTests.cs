using ConCal.Abstractions;
using ConCal.Llm.Parsing;

namespace ConCal.Tests.Llm.Parsing;

/// <summary>Issue #119: each typed entry point maps every JSON field to the correct result-record property.</summary>
public class LlmResponseParserTypedTests
{
    [Fact]
    public void ParseCredits_MapsPrimaryAndFeaturedArtists()
    {
        const string text =
            "{\"items\":[{\"id\":7,\"primary_artists\":[\"Massive Attack\"],\"featured_artists\":[\" Elizabeth Fraser \",\"Horace Andy\"]}]}";

        var result = LlmResponseParser.ParseCredits(text, [7]);

        var item = result.Should().ContainSingle().Which;
        item.Should().BeOfType<CreditBatchResultItem>();
        item.Id.Should().Be(7);
        item.PrimaryArtists.Should().Equal("Massive Attack");
        item.FeaturedArtists.Should().Equal("Elizabeth Fraser", "Horace Andy");
    }

    [Fact]
    public void ParseAlbums_MapsCurators()
    {
        const string text = "{\"items\":[{\"id\":3,\"curators\":[\"Bonobo\"]},{\"id\":4,\"curators\":[]}]}";

        var result = LlmResponseParser.ParseAlbums(text, [3, 4]);

        result.Should().HaveCount(2);
        result[0].Should().BeOfType<AlbumBatchResultItem>();
        result[0].Id.Should().Be(3);
        result[0].Curators.Should().Equal("Bonobo");
        result[1].Id.Should().Be(4);
        result[1].Curators.Should().BeEmpty();
    }

    [Fact]
    public void ParseTitles_MapsFeaturedArtistsAndRemixers()
    {
        const string text =
            "{\"items\":[{\"id\":5,\"remixers\":[\"Four Tet\"],\"featured_artists\":[\"Ellie Goulding\"]}]}";

        var result = LlmResponseParser.ParseTitles(text, [5]);

        var item = result.Should().ContainSingle().Which;
        item.Should().BeOfType<TitleBatchResultItem>();
        item.Id.Should().Be(5);
        item.FeaturedArtists.Should().Equal("Ellie Goulding");
        item.Remixers.Should().Equal("Four Tet");
    }

    [Fact]
    public void ParseCredits_ValidatesPrimaryArtistsBeforeFeaturedArtists()
    {
        const string text = "{\"items\":[{\"id\":1}]}";

        var act = () => LlmResponseParser.ParseCredits(text, [1]);

        act.Should().ThrowExactly<LlmResponseValidationException>()
            .WithMessage("primary_artists missing or not an array");
    }

    [Fact]
    public void ParseTitles_ValidatesFeaturedArtistsBeforeRemixers()
    {
        const string text = "{\"items\":[{\"id\":1}]}";

        var act = () => LlmResponseParser.ParseTitles(text, [1]);

        act.Should().ThrowExactly<LlmResponseValidationException>()
            .WithMessage("featured_artists missing or not an array");
    }
}
