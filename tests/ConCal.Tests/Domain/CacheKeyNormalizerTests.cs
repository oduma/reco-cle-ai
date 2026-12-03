using System.Text;
using ConCal.Domain;

namespace ConCal.Tests.Domain;

public sealed class CacheKeyNormalizerTests
{
    // Explicit escapes so the source file's encoding cannot pre-normalise the strings.
    private const string BjorkNfc = "Björk";          // o-umlaut as one precomposed code point
    private const string BjorkNfd = "Björk";         // 'o' followed by combining diaeresis
    private const string ExpectedBjork = "björk";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData(" \t\r\n ")]
    public void Normalize_NullOrWhitespace_ReturnsEmptyString(string? raw)
    {
        CacheKeyNormalizer.Normalize(raw).Should().NotBeNull().And.BeEmpty();
    }

    [Theory]
    [InlineData("  Daft Punk  ")]
    [InlineData("daft punk")]
    [InlineData("DAFT PUNK")]
    [InlineData("\tDaft Punk\n")]
    public void Normalize_TrimsAndLowerCases(string raw)
    {
        CacheKeyNormalizer.Normalize(raw).Should().Be("daft punk");
    }

    [Fact]
    public void Normalize_InternalWhitespace_IsNotCollapsed()
    {
        CacheKeyNormalizer.Normalize("Daft  Punk").Should().Be("daft  punk");
    }

    [Fact]
    public void Normalize_TestInputs_AreGenuinelyDifferentUnicodeForms()
    {
        BjorkNfc.Should().NotBe(BjorkNfd);
        BjorkNfc.Length.Should().Be(5);
        BjorkNfd.Length.Should().Be(6);
    }

    [Theory]
    [InlineData(BjorkNfc)]
    [InlineData(BjorkNfd)]
    public void Normalize_NfcAndNfdInputs_ReturnIdenticalNfcLowerCase(string raw)
    {
        var result = CacheKeyNormalizer.Normalize(raw);

        result.Should().Be(ExpectedBjork);
        result.Length.Should().Be(5);
        result.IsNormalized(NormalizationForm.FormC).Should().BeTrue();
    }

    [Fact]
    public void Normalize_NfcAndNfdInputs_ProduceOrdinallyEqualKeys()
    {
        var fromNfc = CacheKeyNormalizer.Normalize(BjorkNfc);
        var fromNfd = CacheKeyNormalizer.Normalize(BjorkNfd);

        string.Equals(fromNfc, fromNfd, StringComparison.Ordinal).Should().BeTrue();
    }

    [Fact]
    public void Normalize_NfdWithSurroundingWhitespaceAndUpperCase_IsTrimmedComposedAndLowered()
    {
        CacheKeyNormalizer.Normalize("  BJÖRK ").Should().Be(ExpectedBjork);
    }
}
