using ConCal.Configuration;
using ConCal.Domain;

namespace ConCal.Tests.Domain;

/// <summary>
/// Pass 2 grouping, canonical display selection, RenameMap, stats and idempotency
/// (Epic FR-8 step 3, AC-12). Total order inside a group: weight desc, diacritic-bearing
/// char count desc, casing score desc (mixed 2 &gt; all-upper 1 &gt; lower/no letters 0),
/// then StringComparer.Ordinal asc.
/// </summary>
public sealed class ArtistNameNormalizerSelectionTests
{
    private static ArtistNormalizationResult Run(bool stripLeadingThe, params (string Name, int Count)[] entries)
    {
        var frequencies = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (name, count) in entries)
        {
            frequencies.Add(name, count);
        }

        return ArtistNameNormalizer.Normalize(
            frequencies,
            new NormalizationOptions { StripLeadingTheForMatching = stripLeadingThe });
    }

    private static ArtistNormalizationResult Run(params (string Name, int Count)[] entries) => Run(false, entries);

    private static void AssertStats(ArtistNormalizationResult result, int before, int merged, int after, int renamed)
    {
        result.DistinctBefore.Should().Be(before);
        result.MergedVariants.Should().Be(merged);
        result.DistinctAfter.Should().Be(after);
        result.RenamedVariants.Should().Be(renamed);
    }

    // ---- Guards ------------------------------------------------------------------------------

    [Fact]
    public void Normalize_NullFrequencies_ThrowsArgumentNullException()
    {
        var act = () => ArtistNameNormalizer.Normalize(null!, new NormalizationOptions());

        act.Should().Throw<ArgumentNullException>().WithParameterName("artistFrequencies");
    }

    [Fact]
    public void Normalize_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => ArtistNameNormalizer.Normalize(new Dictionary<string, int> { ["Bjork"] = 1 }, null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("options");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Normalize_SingleNegativeCount_ThrowsArgumentOutOfRangeException(int count)
    {
        var act = () => Run(("Bjork", count));

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Normalize_NegativeCountAnywhereAmongValidEntries_ThrowsArgumentOutOfRangeException(bool strip)
    {
        var first = () => Run(strip, ("Bjork", -1), ("Bj\u00F6rk", 3), ("Radiohead", 2));
        var middle = () => Run(strip, ("Bjork", 5), ("Bj\u00F6rk", -3), ("Radiohead", 2));
        var last = () => Run(strip, ("Bjork", 5), ("Bj\u00F6rk", 3), ("Radiohead", -2));

        first.Should().Throw<ArgumentOutOfRangeException>();
        middle.Should().Throw<ArgumentOutOfRangeException>();
        last.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Normalize_EmptyInput_ReturnsEmptyMapAndAllZeros(bool strip)
    {
        var result = Run(strip);

        result.RenameMap.Should().BeEmpty();
        AssertStats(result, before: 0, merged: 0, after: 0, renamed: 0);
    }

    [Fact]
    public void Normalize_ZeroCounts_AreAllowedAndStillGrouped()
    {
        var result = Run(("Bjork", 0), ("Bj\u00F6rk", 0));

        // Weight tie (0 == 0) -> diacritic form wins.
        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["Bjork"] = "Bj\u00F6rk" });
        AssertStats(result, before: 2, merged: 1, after: 1, renamed: 1);
    }

    // ---- Rule 1: weight (summed frequency) descending ----------------------------------------

    [Fact]
    public void Normalize_FrequencyWinsOverDiacritics()
    {
        var result = Run(("Bjork", 5), ("Bj\u00F6rk", 2));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["Bj\u00F6rk"] = "Bjork" });
        AssertStats(result, before: 2, merged: 1, after: 1, renamed: 1);
    }

    [Fact]
    public void Normalize_FrequencyWinsOverCasingAndOrdinal()
    {
        // "Daft Punk" would win on casing and "DAFT PUNK" on ordinal, but "daft punk" is heaviest.
        var result = Run(("daft punk", 5), ("Daft Punk", 4), ("DAFT PUNK", 4));

        result.RenameMap.Should().Equal(new Dictionary<string, string>
        {
            ["Daft Punk"] = "daft punk",
            ["DAFT PUNK"] = "daft punk",
        });
    }

    [Fact]
    public void Normalize_WhitespaceVariants_AggregateIntoOneCandidateWeight()
    {
        // "  Bj\u00F6rk " (3) + "Bj\u00F6rk" (2) = 5 beats "Bjork" (4); without aggregation Bjork would win.
        var result = Run(("  Bj\u00F6rk ", 3), ("Bj\u00F6rk", 2), ("Bjork", 4));

        result.RenameMap.Should().Equal(new Dictionary<string, string>
        {
            ["  Bj\u00F6rk "] = "Bj\u00F6rk",
            ["Bjork"] = "Bj\u00F6rk",
        });
        AssertStats(result, before: 3, merged: 2, after: 1, renamed: 2);
    }

    [Fact]
    public void Normalize_DecomposedAndComposedVariants_AggregateAndDecomposedRawIsRenamed()
    {
        // NFD (2) + NFC (1) = 3 beats "Bjork" (2). The NFD raw differs ordinally from its NFC
        // canonical, so it is renamed even though it renders identically.
        var result = Run(("Bjo\u0308rk", 2), ("Bj\u00F6rk", 1), ("Bjork", 2));

        result.RenameMap.Should().Equal(new Dictionary<string, string>
        {
            ["Bjo\u0308rk"] = "Bj\u00F6rk",
            ["Bjork"] = "Bj\u00F6rk",
        });
        AssertStats(result, before: 3, merged: 2, after: 1, renamed: 2);
    }

    [Fact]
    public void Normalize_CanonicalIsAlwaysTheCleanedDisplay_EvenForASingleton()
    {
        var result = Run(("  Daft\t Punk\u00A0", 1));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["  Daft\t Punk\u00A0"] = "Daft Punk" });
        AssertStats(result, before: 1, merged: 0, after: 1, renamed: 1);
    }

    [Fact]
    public void Normalize_TypographicVariants_AggregateIntoCleanedCandidate()
    {
        // "Guns N\u2019 Roses" cleans to "Guns N' Roses": 2 + 2 = 4 beats "Guns N Roses" (3).
        var result = Run(("Guns N\u2019 Roses", 2), ("Guns N' Roses", 2), ("Guns N Roses", 3));

        result.RenameMap.Should().Equal(new Dictionary<string, string>
        {
            ["Guns N\u2019 Roses"] = "Guns N' Roses",
            ["Guns N Roses"] = "Guns N' Roses",
        });
    }

    // ---- Rule 2: diacritic-bearing char count descending -------------------------------------

    [Fact]
    public void Normalize_FrequencyTie_DiacriticFormWins()
    {
        // Ordinal alone would pick "Beyonce" ('e' < '\u00E9').
        var result = Run(("Beyonce", 3), ("Beyonc\u00E9", 3));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["Beyonce"] = "Beyonc\u00E9" });
    }

    [Fact]
    public void Normalize_FrequencyTie_MoreDiacriticCharsWin()
    {
        var result = Run(("Motley Crue", 2), ("M\u00F6tley Crue", 2), ("M\u00F6tley Cr\u00FCe", 2));

        result.RenameMap.Should().Equal(new Dictionary<string, string>
        {
            ["Motley Crue"] = "M\u00F6tley Cr\u00FCe",
            ["M\u00F6tley Crue"] = "M\u00F6tley Cr\u00FCe",
        });
    }

    [Fact]
    public void Normalize_DiacriticCount_CountsCharactersNotCombiningMarks()
    {
        // "o\u1ED9": one diacritic-bearing char (U+1ED9 carries TWO marks in FormD).
        // "\u00F6\u00F6": two diacritic-bearing chars. Both key to "oo".
        // Counting chars: 2 > 1 -> "\u00F6\u00F6". (Counting marks would tie 2 == 2 and ordinal
        // would then pick "o\u1ED9".)
        var result = Run(("o\u1ED9", 1), ("\u00F6\u00F6", 1));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["o\u1ED9"] = "\u00F6\u00F6" });
    }

    [Fact]
    public void Normalize_DiacriticsBeatCasingAndOrdinal()
    {
        // "bj\u00F6rk": diacritics 1, casing 0. "Bjork": diacritics 0, casing 2 and ordinally smaller.
        var result = Run(("Bjork", 4), ("bj\u00F6rk", 4));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["Bjork"] = "bj\u00F6rk" });
    }

    [Fact]
    public void Normalize_DiacriticCount_IsMeasuredOnTheCleanedFormCCandidate()
    {
        // The NFD raw "Beyonce\u0301" cleans to "Beyonc\u00E9" (diacritics 1) and wins the tie.
        var result = Run(("Beyonce", 1), ("Beyonce\u0301", 1));

        result.RenameMap.Should().Equal(new Dictionary<string, string>
        {
            ["Beyonce"] = "Beyonc\u00E9",
            ["Beyonce\u0301"] = "Beyonc\u00E9",
        });
    }

    // ---- Rule 3: casing score descending ------------------------------------------------------

    [Fact]
    public void Normalize_FullFrequencyAndDiacriticTie_MixedCaseBeatsAllCapsBeatsLowercase()
    {
        var result = Run(("daft punk", 2), ("DAFT PUNK", 2), ("Daft Punk", 2));

        result.RenameMap.Should().Equal(new Dictionary<string, string>
        {
            ["daft punk"] = "Daft Punk",
            ["DAFT PUNK"] = "Daft Punk",
        });
    }

    [Fact]
    public void Normalize_MixedCaseBeatsAllCaps_EvenThoughAllCapsIsOrdinallySmaller()
    {
        var result = Run(("DAFT PUNK", 1), ("Daft Punk", 1));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["DAFT PUNK"] = "Daft Punk" });
    }

    [Fact]
    public void Normalize_AllCapsBeatsLowercase_EvenThoughLowercaseIsOrdinallySmaller()
    {
        // "'abba" (casing 0) sorts before "ABBA" (casing 1) ordinally ('\'' < 'A'); both key to "abba".
        var result = Run(("'abba", 1), ("ABBA", 1));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["'abba"] = "ABBA" });
    }

    [Fact]
    public void Normalize_CasingScore_IgnoresNonLetters()
    {
        // "R.E.M. 2" has letters all upper (score 1) despite digits/punctuation;
        // "'r.e.m. 2" is lowercase (score 0) and ordinally smaller. Both key to "rem 2".
        var result = Run(("'r.e.m. 2", 1), ("R.E.M. 2", 1));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["'r.e.m. 2"] = "R.E.M. 2" });
    }

    [Fact]
    public void Normalize_MixedCaseBeatsLowercase()
    {
        var result = Run(("daft punk", 1), ("Daft Punk", 1));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["daft punk"] = "Daft Punk" });
    }

    // ---- Rule 4: StringComparer.Ordinal ascending --------------------------------------------

    [Fact]
    public void Normalize_FullTie_FallsBackToOrdinalAscending()
    {
        // Same weight, no diacritics, both all-caps: '-' (0x2D) < '/' (0x2F).
        var result = Run(("AC/DC", 3), ("AC-DC", 3));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["AC/DC"] = "AC-DC" });
        AssertStats(result, before: 2, merged: 1, after: 1, renamed: 1);
    }

    [Fact]
    public void Normalize_FullTie_UsesOrdinalNotCultureComparison()
    {
        // Both mixed case. Ordinal: 'V' (0x56) < 'v' (0x76) -> "DeVotchKa".
        // A culture-aware comparison would order "Devotchka" first.
        var result = Run(("Devotchka", 1), ("DeVotchKa", 1));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["Devotchka"] = "DeVotchKa" });
    }

    [Fact]
    public void Normalize_FullTieWithoutLetters_FallsBackToOrdinalAscending()
    {
        // Both key to "$ 1" and score 0 on casing: ' ' (0x20) < '-' (0x2D).
        var result = Run(("$-1", 1), ("$ 1", 1));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["$-1"] = "$ 1" });
    }

    [Fact]
    public void Normalize_Result_IsIndependentOfInputInsertionOrder()
    {
        var forward = Run(("AC/DC", 3), ("AC-DC", 3), ("daft punk", 2), ("DAFT PUNK", 2), ("Daft Punk", 2));
        var reverse = Run(("Daft Punk", 2), ("DAFT PUNK", 2), ("daft punk", 2), ("AC-DC", 3), ("AC/DC", 3));

        reverse.RenameMap.Should().Equal(forward.RenameMap);
        reverse.Should().BeEquivalentTo(forward);
    }

    // ---- Grouping and the StripLeadingTheForMatching option ----------------------------------

    [Fact]
    public void Normalize_StripFalse_TheBeatlesAndBeatlesStaySeparate()
    {
        var result = Run(false, ("The Beatles", 5), ("Beatles", 2));

        result.RenameMap.Should().BeEmpty();
        AssertStats(result, before: 2, merged: 0, after: 2, renamed: 0);
    }

    [Fact]
    public void Normalize_StripTrue_TheBeatlesAndBeatlesMerge()
    {
        var result = Run(true, ("The Beatles", 5), ("Beatles", 2));

        result.RenameMap.Should().Equal(new Dictionary<string, string> { ["Beatles"] = "The Beatles" });
        AssertStats(result, before: 2, merged: 1, after: 1, renamed: 1);
    }

    [Theory]
    [InlineData(false, 2, 0)]
    [InlineData(true, 1, 1)]
    public void Normalize_TheAndTheThe_MergeOnlyWhenStripping(bool strip, int expectedAfter, int expectedRenamed)
    {
        // strip=true: "The" -> "the" and "The The" -> "the", so they share a group; "The" (2) wins.
        var result = Run(strip, ("The", 2), ("The The", 1));

        result.DistinctAfter.Should().Be(expectedAfter);
        result.RenamedVariants.Should().Be(expectedRenamed);
        if (strip)
        {
            result.RenameMap.Should().Equal(new Dictionary<string, string> { ["The The"] = "The" });
        }
        else
        {
            result.RenameMap.Should().BeEmpty();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Normalize_PunctuationOnlyArtists_AreNeverMerged(bool strip)
    {
        var result = Run(strip, ("!!!", 4), ("?", 4), ("...", 1));

        result.RenameMap.Should().BeEmpty();
        AssertStats(result, before: 3, merged: 0, after: 3, renamed: 0);
    }

    // ---- RenameMap contract and exact stats on a mixed fixture -------------------------------

    private static readonly (string Name, int Count)[] MixedFixture =
    [
        ("Daft Punk", 10), ("daft punk", 2), ("DAFT PUNK", 1), ("  Daft Punk ", 1),
        ("Bj\u00F6rk", 2), ("Bjork", 2),
        ("R.E.M.", 4), ("REM", 1),
        ("AC/DC", 3), ("AC-DC", 3),
        ("Radiohead", 7),
        ("!!!", 1), ("?", 1),
        ("The Beatles", 5), ("Beatles", 2),
        (" Portishead", 1),
    ];

    [Fact]
    public void Normalize_MixedFixtureStripFalse_ProducesExactMapAndStats()
    {
        var result = Run(false, MixedFixture);

        result.RenameMap.Should().Equal(new Dictionary<string, string>
        {
            ["daft punk"] = "Daft Punk",
            ["DAFT PUNK"] = "Daft Punk",
            ["  Daft Punk "] = "Daft Punk",
            ["Bjork"] = "Bj\u00F6rk",
            ["REM"] = "R.E.M.",
            ["AC/DC"] = "AC-DC",
            [" Portishead"] = "Portishead",
        });
        AssertStats(result, before: 16, merged: 6, after: 10, renamed: 7);
    }

    [Fact]
    public void Normalize_MixedFixtureStripTrue_ProducesExactMapAndStats()
    {
        var result = Run(true, MixedFixture);

        result.RenameMap.Should().Equal(new Dictionary<string, string>
        {
            ["daft punk"] = "Daft Punk",
            ["DAFT PUNK"] = "Daft Punk",
            ["  Daft Punk "] = "Daft Punk",
            ["Bjork"] = "Bj\u00F6rk",
            ["REM"] = "R.E.M.",
            ["AC/DC"] = "AC-DC",
            [" Portishead"] = "Portishead",
            ["Beatles"] = "The Beatles",
        });
        AssertStats(result, before: 16, merged: 7, after: 9, renamed: 8);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Normalize_RenameMap_ExcludesUnchangedRawNames(bool strip)
    {
        var result = Run(strip, MixedFixture);

        // Canonical winners and untouched singletons must not appear as keys.
        result.RenameMap.Keys.Should().NotContain(
            ["Daft Punk", "Bj\u00F6rk", "R.E.M.", "AC-DC", "Radiohead", "!!!", "?", "The Beatles"]);
        result.RenameMap.Should().OnlyContain(kv => !string.Equals(kv.Key, kv.Value, StringComparison.Ordinal));
        result.RenamedVariants.Should().Be(result.RenameMap.Count);
        result.MergedVariants.Should().Be(result.DistinctBefore - result.DistinctAfter);
    }

    [Fact]
    public void Normalize_RenameMap_UsesOrdinalKeyComparison()
    {
        var result = Run(("Daft Punk", 5), ("daft punk", 1), ("DAFT PUNK", 1), ("Bjo\u0308rk", 1), ("Bj\u00F6rk", 3));

        result.RenameMap.ContainsKey("daft punk").Should().BeTrue();
        result.RenameMap.ContainsKey("DAFT PUNK").Should().BeTrue();
        // Case-insensitive lookup would find these; ordinal must not.
        result.RenameMap.ContainsKey("Daft Punk").Should().BeFalse();
        result.RenameMap.ContainsKey("Daft punk").Should().BeFalse();
        // Culture/invariant comparison treats NFD and NFC as equal; ordinal must not.
        result.RenameMap.ContainsKey("Bjo\u0308rk").Should().BeTrue();
        result.RenameMap.ContainsKey("Bj\u00F6rk").Should().BeFalse();
        result.RenameMap.TryGetValue("Bj\u00F6rk", out _).Should().BeFalse();
    }

    // ---- Idempotency (AC-12) -----------------------------------------------------------------

    private static readonly (string Name, int Count)[] RichFixture =
    [
        ("Daft Punk", 10), ("daft punk", 2), ("DAFT PUNK", 2), ("  Daft\tPunk ", 1), ("Daft\u00A0Punk", 1),
        ("Bj\u00F6rk", 2), ("Bjork", 2), ("Bjo\u0308rk", 1), ("  Bj\u00F6rk ", 3), ("BJORK", 1),
        ("Beyonc\u00E9", 2), ("Beyonce", 2),
        ("M\u00F6tley Cr\u00FCe", 3), ("Motley Crue", 3), ("M\u00F6tley Crue", 1),
        ("R.E.M.", 4), ("REM", 1), ("rem", 1),
        ("N.E.R.D.", 1), ("NERD", 1),
        ("Guns N\u2019 Roses", 2), ("Guns N' Roses", 2), ("Guns N Roses", 1),
        ("Dr. Dre", 1), ("Dr Dre", 1),
        ("Jay-Z", 3), ("Jay Z", 1), ("JAY-Z", 1),
        ("AC/DC", 3), ("AC-DC", 3), ("Ac/Dc", 0),
        ("Simon & Garfunkel", 4), ("Simon \u2013 Garfunkel", 2), ("Simon Garfunkel", 1),
        ("\u201CWeird Al\u201D Yankovic", 1), ("\"Weird Al\" Yankovic", 1), ("Weird Al Yankovic", 2),
        ("Florence + the Machine", 2), ("Florence the Machine", 1),
        ("A$AP Rocky", 1), ("Ke$ha", 1), ("Kesha", 0),
        ("The Beatles", 5), ("Beatles", 2), ("THE BEATLES", 1),
        ("The", 2), ("The The", 1), ("the the", 1),
        ("Theatre of Tragedy", 1),
        ("!!!", 1), ("?", 1), ("...", 1), ("The !!!", 1),
        ("Sigur R\u00F3s", 1), ("Sigur Ros", 1),
        ("o\u1ED9", 1), ("\u00F6\u00F6", 1),
        ("Radiohead", 7), (" Portishead", 1),
    ];

    private static Dictionary<string, int> ApplyRenameMap(
        IEnumerable<(string Name, int Count)> entries,
        IReadOnlyDictionary<string, string> renameMap)
    {
        var renamed = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (name, count) in entries)
        {
            var target = renameMap.TryGetValue(name, out var canonical) ? canonical : name;
            renamed[target] = renamed.TryGetValue(target, out var existing) ? existing + count : count;
        }

        return renamed;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Normalize_SecondRunOnRenamedDistribution_IsStrictlyIdempotent(bool strip)
    {
        var options = new NormalizationOptions { StripLeadingTheForMatching = strip };
        var first = Run(strip, RichFixture);

        // Sanity: the fixture actually exercises merging and renaming.
        first.MergedVariants.Should().BePositive();
        first.RenamedVariants.Should().BePositive();

        var renamedDistribution = ApplyRenameMap(RichFixture, first.RenameMap);
        renamedDistribution.Values.Sum().Should().Be(RichFixture.Sum(e => e.Count));
        renamedDistribution.Count.Should().Be(first.DistinctAfter);

        var second = ArtistNameNormalizer.Normalize(renamedDistribution, options);

        second.RenameMap.Should().BeEmpty();
        second.MergedVariants.Should().Be(0);
        second.RenamedVariants.Should().Be(0);
        second.DistinctBefore.Should().Be(second.DistinctAfter);
        second.DistinctBefore.Should().Be(first.DistinctAfter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Normalize_DoesNotMutateInput(bool strip)
    {
        var frequencies = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Bjork"] = 5,
            ["Bj\u00F6rk"] = 2,
            ["The Beatles"] = 1,
        };
        var snapshot = new Dictionary<string, int>(frequencies, StringComparer.Ordinal);

        ArtistNameNormalizer.Normalize(frequencies, new NormalizationOptions { StripLeadingTheForMatching = strip });

        frequencies.Should().Equal(snapshot);
    }
}
