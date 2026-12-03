using System.Text;
using ConCal.Domain;

namespace ConCal.Tests.Domain;

/// <summary>
/// Pass 2 surface cleanup (Epic FR-8 step 1, AC-11): FormC, typographic quote/dash folding,
/// whitespace collapsing and trimming. All non-ASCII characters are written as escapes so the
/// source file's encoding cannot pre-normalise the inputs.
/// </summary>
public sealed class ArtistNameNormalizerCleanupTests
{
    [Fact]
    public void CleanDisplayName_Null_ThrowsArgumentNullExceptionNamingRaw()
    {
        var act = () => ArtistNameNormalizer.CleanDisplayName(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("raw");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\u00A0")]
    [InlineData(" \t\r\n\u00A0 ")]
    public void CleanDisplayName_EmptyOrWhitespaceOnly_ReturnsEmptyString(string raw)
    {
        ArtistNameNormalizer.CleanDisplayName(raw).Should().BeEmpty();
    }

    [Fact]
    public void CleanDisplayName_DecomposedInput_IsRecomposedToFormC()
    {
        const string bjorkNfd = "Bjo\u0308rk";
        const string bjorkNfc = "Bj\u00F6rk";

        var cleaned = ArtistNameNormalizer.CleanDisplayName(bjorkNfd);

        cleaned.Should().Be(bjorkNfc);
        cleaned.IsNormalized(NormalizationForm.FormC).Should().BeTrue();
        cleaned.Length.Should().Be(5);
    }

    [Fact]
    public void CleanDisplayName_MultipleDecomposedCharacters_AreAllRecomposed()
    {
        // "Mo\u0308tley Cru\u0308e" -> "M\u00F6tley Cr\u00FCe"
        ArtistNameNormalizer.CleanDisplayName("Mo\u0308tley Cru\u0308e")
            .Should().Be("M\u00F6tley Cr\u00FCe");
    }

    [Theory]
    [InlineData("Guns N\u2019 Roses", "Guns N' Roses")] // right single quotation mark
    [InlineData("Guns N\u2018 Roses", "Guns N' Roses")] // left single quotation mark
    [InlineData("Guns N\u201B Roses", "Guns N' Roses")] // single high-reversed-9 quotation mark
    [InlineData("Guns N\u2032 Roses", "Guns N' Roses")] // prime
    [InlineData("\u2018\u2019\u201B\u2032", "''''")]
    public void CleanDisplayName_TypographicSingleQuotes_BecomeAsciiApostrophe(string raw, string expected)
    {
        ArtistNameNormalizer.CleanDisplayName(raw).Should().Be(expected);
    }

    [Theory]
    [InlineData("\u201CWeird Al\u201D Yankovic", "\"Weird Al\" Yankovic")]
    [InlineData("\u201C\u201D", "\"\"")]
    public void CleanDisplayName_TypographicDoubleQuotes_BecomeAsciiDoubleQuote(string raw, string expected)
    {
        ArtistNameNormalizer.CleanDisplayName(raw).Should().Be(expected);
    }

    [Theory]
    [InlineData("Simon \u2013 Garfunkel", "Simon - Garfunkel")] // en dash
    [InlineData("Simon \u2014 Garfunkel", "Simon - Garfunkel")] // em dash
    [InlineData("A\u2013B\u2014C", "A-B-C")]
    public void CleanDisplayName_EnAndEmDash_BecomeHyphenMinus(string raw, string expected)
    {
        ArtistNameNormalizer.CleanDisplayName(raw).Should().Be(expected);
    }

    [Theory]
    [InlineData("  Daft\t  Punk  ", "Daft Punk")]
    [InlineData("Daft\u00A0Punk", "Daft Punk")]           // NBSP
    [InlineData("Daft\u00A0\u00A0 \tPunk", "Daft Punk")]  // mixed whitespace run
    [InlineData("\r\nDaft\nPunk\r\n", "Daft Punk")]
    [InlineData("Daft\u2003Punk", "Daft Punk")]           // em space
    [InlineData("Daft\u3000Punk", "Daft Punk")]           // ideographic space
    [InlineData("\u00A0Daft Punk\u00A0", "Daft Punk")]
    [InlineData("A  B   C    D", "A B C D")]
    public void CleanDisplayName_WhitespaceRuns_CollapseToSingleAsciiSpaceAndEndsAreTrimmed(string raw, string expected)
    {
        ArtistNameNormalizer.CleanDisplayName(raw).Should().Be(expected);
    }

    [Theory]
    [InlineData("Daft Punk")]
    [InlineData("R.E.M.")]
    [InlineData("AC/DC")]
    [InlineData("!!!")]
    [InlineData("Guns N' Roses")]
    [InlineData("Bj\u00F6rk")]
    public void CleanDisplayName_AlreadyCleanInput_IsReturnedUnchanged(string raw)
    {
        ArtistNameNormalizer.CleanDisplayName(raw).Should().Be(raw);
    }

    [Fact]
    public void CleanDisplayName_PreservesCasingAndOtherPunctuation()
    {
        // Cleanup is display-preserving: no lowercasing, no diacritic stripping, no punctuation removal.
        ArtistNameNormalizer.CleanDisplayName("  BEYONC\u00C9 & Jay-Z / R.E.M. + A$AP ")
            .Should().Be("BEYONC\u00C9 & Jay-Z / R.E.M. + A$AP");
    }

    [Fact]
    public void CleanDisplayName_CombinedFolding_AppliesAllRulesTogether()
    {
        ArtistNameNormalizer.CleanDisplayName("\t\u201CGuns N\u2019\u00A0 Roses\u201D \u2014  Live ")
            .Should().Be("\"Guns N' Roses\" - Live");
    }

    [Theory]
    [InlineData("  Daft\t  Punk  ")]
    [InlineData("Bjo\u0308rk")]
    [InlineData("\u201CWeird Al\u201D \u2013 Yankovic\u00A0")]
    [InlineData("Guns N\u2019 Roses")]
    public void CleanDisplayName_IsIdempotent(string raw)
    {
        var once = ArtistNameNormalizer.CleanDisplayName(raw);

        ArtistNameNormalizer.CleanDisplayName(once).Should().Be(once);
    }
}
