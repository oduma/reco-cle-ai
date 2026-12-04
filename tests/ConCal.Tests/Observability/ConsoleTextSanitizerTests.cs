using ConCal.Observability;

namespace ConCal.Tests.Observability;

public sealed class ConsoleTextSanitizerTests
{
    // Explicit escapes throughout so the source file's encoding cannot alter the inputs.
    private const string Esc = "\u001b";
    private const string Bel = "\u0007";
    private const string Emoji = "\U0001F3B8"; // guitar: a non-BMP surrogate pair

    [Fact]
    public void Sanitize_Null_ReturnsEmptyString()
    {
        ConsoleTextSanitizer.Sanitize(null).Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Sanitize_Empty_ReturnsEmptyString()
    {
        ConsoleTextSanitizer.Sanitize(string.Empty).Should().BeEmpty();
    }

    [Theory]
    // CSI sequences
    [InlineData(Esc + "[31mRed" + Esc + "[0m", "Red")]
    [InlineData("a" + Esc + "[2Ab" + Esc + "[10;20Hc", "abc")]
    [InlineData("keep" + Esc + "[31;1", "keep")]
    [InlineData("keep" + Esc + "[", "keep")]
    [InlineData(Esc + "[~x", "x")]
    [InlineData(Esc + "[@x", "x")]
    // OSC sequences
    [InlineData("a" + Esc + "]0;title" + Bel + "b", "ab")]
    [InlineData("a" + Esc + "]8;;http://x" + Esc + "\\b", "ab")]
    [InlineData("a" + Esc + "]0;t" + Esc + "x" + Bel + "b", "ab")]
    [InlineData("a" + Esc + "]0;never ends", "a")]
    [InlineData("a" + Esc + "]0;ends in esc" + Esc, "a")]
    [InlineData("a" + Esc + "]", "a")]
    // Lone ESC
    [InlineData("tail" + Esc, "tail")]
    [InlineData("a" + Esc + "Xb", "aXb")]
    // Whitespace controls become spaces
    [InlineData("a\rb\nc\td", "a b c d")]
    [InlineData("\r\n\t", "   ")]
    // Other C0, DEL and C1 controls are dropped
    [InlineData("a\0b", "ab")]
    [InlineData("a\u0001\u001fb", "ab")]
    [InlineData("a\u007fb", "ab")]
    [InlineData("a\u0080b", "ab")]
    [InlineData("a\u0085b", "ab")]
    [InlineData("a\u009fb", "ab")]
    // BiDi / format controls are dropped
    [InlineData("a\u061Cb", "ab")]
    [InlineData("a\u200Eb", "ab")]
    [InlineData("a\u200Fb", "ab")]
    [InlineData("a\u202Ab", "ab")]
    [InlineData("a\u202Bb", "ab")]
    [InlineData("a\u202Cb", "ab")]
    [InlineData("a\u202Db", "ab")]
    [InlineData("a\u202Eb", "ab")]
    [InlineData("a\u2066b", "ab")]
    [InlineData("a\u2067b", "ab")]
    [InlineData("a\u2068b", "ab")]
    [InlineData("a\u2069b", "ab")]
    public void Sanitize_StripsOrReplacesUnsafeCharacters(string input, string expected)
    {
        ConsoleTextSanitizer.Sanitize(input).Should().Be(expected);
    }

    [Theory]
    [InlineData("Plain ASCII text 123 !~")]
    [InlineData("Bj\u00f6rk")]
    [InlineData("Bjo\u0308rk")]
    [InlineData("Sigur R\u00f3s \u00a0 \u00ff")]
    [InlineData("\u061B\u061D")]
    [InlineData("\u200D\u2010\u2029")]
    [InlineData("\u202F\u2065\u206A")]
    [InlineData(Emoji + " " + Emoji)]
    [InlineData("\u65e5\u672c")]
    public void Sanitize_SafeText_IsKeptVerbatim(string input)
    {
        ConsoleTextSanitizer.Sanitize(input).Should().Be(input);
    }

    [Fact]
    public void Sanitize_MixedInput_AppliesAllRulesInOneScan()
    {
        var input = Esc + "[1m" + Emoji + " Bj\u00f6rk\u202E\r\n" + Esc + "]0;x" + Bel + "\u0085end";

        ConsoleTextSanitizer.Sanitize(input).Should().Be(Emoji + " Bj\u00f6rk  end");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SanitizeWithMaxLength_NonPositive_Throws(int maxLength)
    {
        var act = () => ConsoleTextSanitizer.Sanitize("abc", maxLength);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxLength");
    }

    [Theory]
    [InlineData("abcde", 5, "abcde")]
    [InlineData("abc", 5, "abc")]
    [InlineData("abcdefghij", 5, "ab...")]
    [InlineData("abcdefghij", 3, "...")]
    [InlineData("abcdefghij", 2, "..")]
    [InlineData("abcdefghij", 1, ".")]
    [InlineData("a", 1, "a")]
    [InlineData("ab", 2, "ab")]
    public void SanitizeWithMaxLength_TruncatesWithEllipsis(string input, int maxLength, string expected)
    {
        var result = ConsoleTextSanitizer.Sanitize(input, maxLength);

        result.Should().Be(expected);
        result.Length.Should().BeLessThanOrEqualTo(maxLength);
    }

    [Fact]
    public void SanitizeWithMaxLength_NullInput_ReturnsEmptyString()
    {
        ConsoleTextSanitizer.Sanitize(null, 5).Should().BeEmpty();
    }

    [Fact]
    public void SanitizeWithMaxLength_SanitizesBeforeMeasuring()
    {
        // 13 raw chars, but only "Red" (3) survives sanitizing, which fits.
        ConsoleTextSanitizer.Sanitize(Esc + "[31mRed" + Esc + "[0m", 3).Should().Be("Red");
    }

    [Fact]
    public void SanitizeWithMaxLength_CutBetweenSurrogates_KeepsPairIntact()
    {
        // "a" + pair + "bcd": cut at maxLength - 3 = 2 would land between the high and low surrogate.
        var result = ConsoleTextSanitizer.Sanitize("a" + Emoji + "bcd", 5);

        result.Should().Be("a...");
        char.IsHighSurrogate(result[^4]).Should().BeFalse();
    }

    [Fact]
    public void SanitizeWithMaxLength_CutAfterCompletePair_KeepsPair()
    {
        var result = ConsoleTextSanitizer.Sanitize("a" + Emoji + "bcdef", 6);

        result.Should().Be("a" + Emoji + "...");
    }

    [Fact]
    public void SanitizeWithMaxLength_LoneHighSurrogateBeforeCut_IsNotTreatedAsPair()
    {
        // A malformed lone high surrogate followed by a normal char is not a pair, so no back-off.
        var result = ConsoleTextSanitizer.Sanitize("a\uD83Cbcdef", 5);

        result.Should().Be("a\uD83C...");
    }

    [Fact]
    public void JoinForLog_FewerThanMaxItems_JoinsAll()
    {
        ConsoleTextSanitizer.JoinForLog(["a", "b"], 3, 10).Should().Be("a, b");
    }

    [Fact]
    public void JoinForLog_ExactlyMaxItems_HasNoSuffix()
    {
        ConsoleTextSanitizer.JoinForLog(["a", "b", "c"], 3, 10).Should().Be("a, b, c");
    }

    [Fact]
    public void JoinForLog_MoreThanMaxItems_AppendsRemainderCount()
    {
        ConsoleTextSanitizer.JoinForLog(["a", "b", "c", "d", "e"], 2, 10).Should().Be("a, b, ... (+3 more)");
    }

    [Fact]
    public void JoinForLog_ZeroMaxItems_ReportsOnlyTheCount()
    {
        ConsoleTextSanitizer.JoinForLog(["a", "b"], 0, 10).Should().Be("... (+2 more)");
    }

    [Fact]
    public void JoinForLog_Empty_ReturnsEmptyString()
    {
        ConsoleTextSanitizer.JoinForLog([], 3, 10).Should().BeEmpty();
    }

    [Fact]
    public void JoinForLog_SanitizesAndTruncatesEachItem()
    {
        var result = ConsoleTextSanitizer.JoinForLog([Esc + "[31mRed\nLine", "abcdefghij"], 5, 6);

        result.Should().Be("Red..., abc...");
    }

    [Fact]
    public void JoinForLog_EnumeratesSourceOnlyOnce()
    {
        var enumerations = 0;
        IEnumerable<string> Source()
        {
            enumerations++;
            yield return "a";
            yield return "b";
            yield return "c";
        }

        ConsoleTextSanitizer.JoinForLog(Source(), 1, 10).Should().Be("a, ... (+2 more)");
        enumerations.Should().Be(1);
    }

    [Fact]
    public void JoinForLog_NullValues_Throws()
    {
        var act = () => ConsoleTextSanitizer.JoinForLog(null!, 1, 10);

        act.Should().Throw<ArgumentNullException>().WithParameterName("values");
    }

    [Fact]
    public void JoinForLog_NegativeMaxItems_Throws()
    {
        var act = () => ConsoleTextSanitizer.JoinForLog(["a"], -1, 10);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxItems");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void JoinForLog_NonPositiveMaxItemLength_ThrowsEvenForEmptyInput(int maxItemLength)
    {
        var act = () => ConsoleTextSanitizer.JoinForLog([], 1, maxItemLength);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("maxItemLength");
    }
}
