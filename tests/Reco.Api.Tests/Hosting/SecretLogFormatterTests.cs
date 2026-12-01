// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #45, Epic #2 FR-5.4) - safe startup log text for a secret value.
//
//   public static class SecretLogFormatter
//       public const int MinLengthForPrefix = 8;
//       public const int PrefixLength       = 4;
//       public static string Describe(string? secret)
//
//   * null / empty / whitespace         → "NOT SET"
//   * length < 8                        → "set"            (never any substring of a short key)
//   * length >= 8                       → first 4 chars + "…" (never the full key)
// ─────────────────────────────────────────────────────────────────────────────

using Reco.Api.Hosting;

namespace Reco.Api.Tests.Hosting;

public sealed class SecretLogFormatterTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Describe_MissingSecret_ReturnsNotSet(string? secret) =>
        SecretLogFormatter.Describe(secret).Should().Be("NOT SET");

    [Theory]
    [InlineData("a")]
    [InlineData("abcd")]
    [InlineData("abcdefg")]
    public void Describe_ShortSecret_ReturnsSetWithoutAnySubstring(string secret) =>
        SecretLogFormatter.Describe(secret).Should().Be("set");

    [Theory]
    [InlineData("abcdefgh", "abcd…")]
    [InlineData("AIzaSyVeryLongGeminiKey1234567890", "AIza…")]
    public void Describe_LongSecret_ReturnsShortPrefixOnly(string secret, string expected)
    {
        var described = SecretLogFormatter.Describe(secret);

        described.Should().Be(expected);
        described.Should().NotContain(secret);
    }

    [Fact]
    public void Constants_ExposeThePrefixPolicy()
    {
        SecretLogFormatter.MinLengthForPrefix.Should().Be(8);
        SecretLogFormatter.PrefixLength.Should().Be(4);
    }
}
