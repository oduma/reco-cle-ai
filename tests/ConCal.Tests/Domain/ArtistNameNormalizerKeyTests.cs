using ConCal.Domain;

namespace ConCal.Tests.Domain;

/// <summary>
/// Pass 2 canonical comparison key (Epic FR-8 step 2, AC-11). Pipeline under test:
/// CleanDisplayName -> ToLowerInvariant -> FormD -> drop NonSpacingMark -> FormC ("lowered");
/// optional single leading "the " strip (only when lowered.Length &gt; 4); remove ' and .;
/// replace remaining char.IsPunctuation with ' '; collapse and trim spaces; empty result
/// falls back to CleanDisplayName(x).ToLowerInvariant().
/// </summary>
public sealed class ArtistNameNormalizerKeyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BuildComparisonKey_Null_ThrowsArgumentNullExceptionNamingRawOrCleaned(bool stripLeadingThe)
    {
        var act = () => ArtistNameNormalizer.BuildComparisonKey(null!, stripLeadingThe);

        act.Should().Throw<ArgumentNullException>().WithParameterName("rawOrCleaned");
    }

    // ---- Key equivalence (Unit test criteria: "Key equivalence") ----------------------------

    public static TheoryData<string, string, string> EquivalentPairs => new()
    {
        { "Bj\u00F6rk", "Bjork", "bjork" },
        { "Beyonc\u00E9", "Beyonce", "beyonce" },
        { "M\u00F6tley Cr\u00FCe", "Motley Crue", "motley crue" },
        { "R.E.M.", "REM", "rem" },
        { "N.E.R.D.", "NERD", "nerd" },
        { "Guns N\u2019 Roses", "Guns N Roses", "guns n roses" },
        { "Dr. Dre", "Dr Dre", "dr dre" },
        { "Jay-Z", "Jay Z", "jay z" },
        { "AC/DC", "AC-DC", "ac dc" },
        { "  DAFT   punk ", "Daft Punk", "daft punk" },
        { "Bjo\u0308rk", "Bj\u00F6rk", "bjork" },                 // NFD vs NFC
        { "BJ\u00D6RK", "bjork", "bjork" },                       // upper-case diacritic
        { "Sigur R\u00F3s", "Sigur Ros", "sigur ros" },
        { "Ni\u00F1o", "Nino", "nino" },
        { "Fran\u00E7oise Hardy", "Francoise Hardy", "francoise hardy" },
        { "Guns N' Roses", "Guns N Roses", "guns n roses" },
        { "Guns N\u2032 Roses", "Guns N Roses", "guns n roses" },
        { "Simon \u2013 Garfunkel", "Simon Garfunkel", "simon garfunkel" },
        { "Daft\u00A0Punk", "Daft Punk", "daft punk" },
        { "\u201CWeird Al\u201D Yankovic", "Weird Al Yankovic", "weird al yankovic" },
    };

    [Theory]
    [MemberData(nameof(EquivalentPairs))]
    public void BuildComparisonKey_EquivalentVariants_ProduceTheSameExactKey(string left, string right, string expectedKey)
    {
        foreach (var strip in new[] { false, true })
        {
            ArtistNameNormalizer.BuildComparisonKey(left, strip).Should().Be(expectedKey);
            ArtistNameNormalizer.BuildComparisonKey(right, strip).Should().Be(expectedKey);
        }
    }

    [Theory]
    [InlineData("R.E.M.", "rem")]          // periods removed, NOT replaced by spaces
    [InlineData("AC/DC", "ac dc")]         // '/' is punctuation -> space
    [InlineData("AC-DC", "ac dc")]         // '-' is punctuation -> space
    [InlineData("Jay-Z", "jay z")]
    [InlineData("Guns N' Roses", "guns n roses")] // apostrophe removed, NOT replaced by a space
    [InlineData("O'Connor", "oconnor")]
    [InlineData("Simon & Garfunkel", "simon garfunkel")]       // '&' is OtherPunctuation -> space, collapsed
    [InlineData("Florence + the Machine", "florence + the machine")] // '+' is a MathSymbol -> kept
    [InlineData("A$AP Rocky", "a$ap rocky")]                   // '$' is a CurrencySymbol -> kept
    [InlineData("Ke$ha", "ke$ha")]
    [InlineData("(hed) p.e.", "hed pe")]                       // brackets are punctuation
    [InlineData("Under_score", "under score")]                 // '_' is ConnectorPunctuation
    [InlineData("#1 Hits", "1 hits")]                          // '#' is OtherPunctuation
    [InlineData("Panic! at the Disco", "panic at the disco")]
    [InlineData("  ", "")]
    [InlineData("", "")]
    public void BuildComparisonKey_PunctuationRules_ProduceExactKey(string raw, string expectedKey)
    {
        ArtistNameNormalizer.BuildComparisonKey(raw, stripLeadingThe: false).Should().Be(expectedKey);
    }

    [Fact]
    public void BuildComparisonKey_Ampersand_IsTreatedAsPunctuation()
    {
        ArtistNameNormalizer.BuildComparisonKey("Simon & Garfunkel", false)
            .Should().Be(ArtistNameNormalizer.BuildComparisonKey("Simon - Garfunkel", false));
    }

    [Fact]
    public void BuildComparisonKey_PlusAndDollar_AreSymbolsAndKeepKeysDistinct()
    {
        ArtistNameNormalizer.BuildComparisonKey("Florence + the Machine", false)
            .Should().NotBe(ArtistNameNormalizer.BuildComparisonKey("Florence the Machine", false));
        ArtistNameNormalizer.BuildComparisonKey("Ke$ha", false)
            .Should().NotBe(ArtistNameNormalizer.BuildComparisonKey("Kesha", false));
    }

    [Theory]
    [InlineData("Radiohead", "Portishead")]
    [InlineData("Ke$ha", "Kesha")]
    [InlineData("!!!", "?")]
    [InlineData("REM", "R E M")]
    public void BuildComparisonKey_DistinctArtists_ProduceDistinctKeys(string left, string right)
    {
        ArtistNameNormalizer.BuildComparisonKey(left, false)
            .Should().NotBe(ArtistNameNormalizer.BuildComparisonKey(right, false));
    }

    // ---- Leading "the" handling (Unit test criteria: "The handling") ------------------------

    [Fact]
    public void BuildComparisonKey_StripFalse_TheBeatlesDiffersFromBeatles()
    {
        ArtistNameNormalizer.BuildComparisonKey("The Beatles", false).Should().Be("the beatles");
        ArtistNameNormalizer.BuildComparisonKey("Beatles", false).Should().Be("beatles");
    }

    [Fact]
    public void BuildComparisonKey_StripTrue_TheBeatlesEqualsBeatles()
    {
        ArtistNameNormalizer.BuildComparisonKey("The Beatles", true).Should().Be("beatles");
        ArtistNameNormalizer.BuildComparisonKey("Beatles", true).Should().Be("beatles");
    }

    [Theory]
    [InlineData("The", false, "the")]
    [InlineData("The", true, "the")]           // artist literally named "The" is preserved
    [InlineData("THE", true, "the")]
    [InlineData("The The", false, "the the")]
    [InlineData("The The", true, "the")]       // only ONE leading "the " is stripped
    [InlineData("The The The", true, "the the")]
    [InlineData("THE BEATLES", true, "beatles")]                // lowercasing happens before the check
    [InlineData("the beatles", true, "beatles")]
    [InlineData("The   Beatles", true, "beatles")]              // cleanup collapses whitespace first
    [InlineData("\u00A0The\tBeatles ", true, "beatles")]
    [InlineData("Th\u00E9 Beatles", true, "beatles")]           // diacritics stripped before the check
    [InlineData("Theatre of Tragedy", true, "theatre of tragedy")] // no "the " prefix
    [InlineData("Theatre of Tragedy", false, "theatre of tragedy")]
    [InlineData("The-Dream", true, "the dream")]                // check runs before punctuation -> space
    [InlineData("Florence + the Machine", true, "florence + the machine")] // only a LEADING "the "
    [InlineData("Beatles, The", true, "beatles the")]
    public void BuildComparisonKey_LeadingThe_ProducesExactKey(string raw, bool strip, string expectedKey)
    {
        ArtistNameNormalizer.BuildComparisonKey(raw, strip).Should().Be(expectedKey);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BuildComparisonKey_TheFollowedOnlyByCombiningMark_IsNotStrippedBecauseLoweredLengthIsFour(bool strip)
    {
        // Cleanup keeps "The \u0301" (a combining mark is not whitespace). After diacritic removal
        // lowered == "the " which starts with "the " but has Length == 4, so it is NOT stripped,
        // and the final collapse/trim yields "the" (not the punctuation-only fallback).
        ArtistNameNormalizer.BuildComparisonKey("The \u0301", strip).Should().Be("the");
    }

    // ---- Punctuation-only fallback (Unit test criteria: "Punctuation-only") -----------------

    [Theory]
    [InlineData("!!!", "!!!")]
    [InlineData("?", "?")]
    [InlineData("...", "...")]
    [InlineData("'", "'")]
    [InlineData("  !!!  ", "!!!")]                 // fallback is the CLEANED form
    [InlineData("\u2019\u2019", "''")]             // fallback applies typographic folding
    [InlineData("\u201C?\u201D", "\"?\"")]
    [InlineData("-\u2013\u2014", "---")]
    public void BuildComparisonKey_PunctuationOnly_FallsBackToLowercasedCleanedDisplay(string raw, string expectedKey)
    {
        ArtistNameNormalizer.BuildComparisonKey(raw, false).Should().Be(expectedKey);
        ArtistNameNormalizer.BuildComparisonKey(raw, true).Should().Be(expectedKey);
    }

    [Fact]
    public void BuildComparisonKey_PunctuationOnlyArtists_NeverCollide()
    {
        var bang = ArtistNameNormalizer.BuildComparisonKey("!!!", true);
        var question = ArtistNameNormalizer.BuildComparisonKey("?", true);

        bang.Should().Be("!!!");
        question.Should().Be("?");
        bang.Should().NotBe(question);
    }

    [Fact]
    public void BuildComparisonKey_PunctuationOnlyFallback_DoesNotStripDiacritics()
    {
        // The fallback is exactly CleanDisplayName(x).ToLowerInvariant(): combining marks survive.
        ArtistNameNormalizer.BuildComparisonKey("!\u0301", false).Should().Be("!\u0301");
    }

    [Fact]
    public void BuildComparisonKey_PunctuationOnlyFallback_DoesNotStripLeadingThe()
    {
        // strip=true: "the !!!" -> "!!!" -> "" -> fallback "the !!!" (no "the" stripping in fallback).
        ArtistNameNormalizer.BuildComparisonKey("The !!!", true).Should().Be("the !!!");
        ArtistNameNormalizer.BuildComparisonKey("THE ...", true).Should().Be("the ...");

        // strip=false: the word "the" survives, so no fallback is needed.
        ArtistNameNormalizer.BuildComparisonKey("The !!!", false).Should().Be("the");
    }

    // ---- General properties ------------------------------------------------------------------

    [Theory]
    [InlineData("R.E.M.")]
    [InlineData("M\u00F6tley Cr\u00FCe")]
    [InlineData("  Guns N\u2019 Roses ")]
    [InlineData("AC/DC")]
    [InlineData("!!!")]
    public void BuildComparisonKey_RawAndCleanedInputs_ProduceTheSameKey(string raw)
    {
        var cleaned = ArtistNameNormalizer.CleanDisplayName(raw);

        foreach (var strip in new[] { false, true })
        {
            ArtistNameNormalizer.BuildComparisonKey(cleaned, strip)
                .Should().Be(ArtistNameNormalizer.BuildComparisonKey(raw, strip));
        }
    }

    [Theory]
    [InlineData("  DAFT \t  punk  ")]
    [InlineData("Simon  &  Garfunkel")]
    [InlineData("(((hed))) p.e.")]
    public void BuildComparisonKey_Result_HasNoLeadingTrailingOrRepeatedSpaces(string raw)
    {
        var key = ArtistNameNormalizer.BuildComparisonKey(raw, false);

        key.Should().NotStartWith(" ").And.NotEndWith(" ").And.NotContain("  ");
    }
}
