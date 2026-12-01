using Reco.Domain.Common;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts):
//   public sealed class PromptTemplate : ValueObject
//   {
//       // null -> DomainException; empty and whitespace allowed; stored verbatim (NOT trimmed).
//       public static PromptTemplate Create(string? text);
//       public string Text { get; }
//
//       // Mirrors legacy AiPromptService.BuildSystemInstruction exactly:
//       //   body     = Text.Replace("{minTracks}", min).Replace("{maxTracks}", max)       (Ordinal)
//       //   appendix = responseFormatAppendix.Replace(...same two tokens...)              (Ordinal)
//       //   return body + appendix;   // no separator added (the legacy appendix starts with "\n\n")
//       // Numbers formatted with CultureInfo.InvariantCulture.
//       // trackRange / responseFormatAppendix null -> ArgumentNullException.
//       public string BuildSystemInstruction(TrackCountRange trackRange, string responseFormatAppendix);
//   }
//   Equality component: Text (ordinal, case-sensitive).
public class PromptTemplateTests
{
    private static readonly TrackCountRange Range = TrackCountRange.Create(10, 20);

    [Fact]
    public void Create_Null_ThrowsDomainException()
    {
        Action act = () => PromptTemplate.Create(null);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("  padded  ")]
    public void Create_KeepsTextVerbatim(string text)
    {
        PromptTemplate.Create(text).Text.Should().Be(text);
    }

    [Fact]
    public void Build_NoTokens_ConcatenatesTemplateAndAppendixWithoutSeparator()
    {
        var result = PromptTemplate.Create("Be a curator.").BuildSystemInstruction(Range, "\n\nReturn JSON.");

        result.Should().Be("Be a curator.\n\nReturn JSON.");
    }

    [Fact]
    public void Build_TokensOnceInTemplate_AreSubstituted()
    {
        var result = PromptTemplate.Create("Suggest {minTracks} to {maxTracks} songs.")
            .BuildSystemInstruction(Range, "");

        result.Should().Be("Suggest 10 to 20 songs.");
    }

    [Fact]
    public void Build_TokensSeveralTimesInBoth_AreAllSubstituted()
    {
        var result = PromptTemplate.Create("{minTracks}/{maxTracks}/{minTracks}/{maxTracks}")
            .BuildSystemInstruction(TrackCountRange.Create(3, 7), "|{maxTracks}-{minTracks}-{maxTracks}");

        result.Should().Be("3/7/3/7|7-3-7");
    }

    [Fact]
    public void Build_TokensOnlyInAppendix_AreSubstituted()
    {
        var result = PromptTemplate.Create("Plain.")
            .BuildSystemInstruction(Range, " Return between {minTracks} and {maxTracks} tracks.");

        result.Should().Be("Plain. Return between 10 and 20 tracks.");
    }

    [Fact]
    public void Build_EmptyTemplate_ReturnsSubstitutedAppendixOnly()
    {
        PromptTemplate.Create(string.Empty).BuildSystemInstruction(Range, "\n\n{minTracks}")
            .Should().Be("\n\n10");
    }

    [Fact]
    public void Build_TokenMatchingIsCaseSensitive()
    {
        PromptTemplate.Create("{MinTracks} {MAXTRACKS}").BuildSystemInstruction(Range, "")
            .Should().Be("{MinTracks} {MAXTRACKS}");
    }

    [Fact]
    public void Build_NumbersAreCultureInvariant()
    {
        var original = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("ar-SA");

            PromptTemplate.Create("{minTracks}-{maxTracks}")
                .BuildSystemInstruction(TrackCountRange.Create(1000, 2000), "")
                .Should().Be("1000-2000");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = original;
        }
    }

    [Fact]
    public void Build_NullRange_ThrowsArgumentNullException()
    {
        Action act = () => PromptTemplate.Create("x").BuildSystemInstruction(null!, "");

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Build_NullAppendix_ThrowsArgumentNullException()
    {
        Action act = () => PromptTemplate.Create("x").BuildSystemInstruction(Range, null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Build_WithDefaultAppendix_SubstitutesTrackCountsInAppendix()
    {
        var result = PromptTemplate.Create("T").BuildSystemInstruction(Range, PromptDefaults.ResponseFormatAppendix);

        result.Should().StartWith("T\n\n")
            .And.Contain("Return between 10 and 20 tracks.")
            .And.NotContain("{minTracks}")
            .And.NotContain("{maxTracks}");
    }

    [Fact]
    public void Equality_FollowsText()
    {
        (PromptTemplate.Create("a") == PromptTemplate.Create("a")).Should().BeTrue();
        (PromptTemplate.Create("a") != PromptTemplate.Create("A")).Should().BeTrue();
    }
}
