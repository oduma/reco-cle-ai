using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations):
//   public static class TrackMatchingPolicy
//   {
//       // null/whitespace -> ""; ToLowerInvariant; Regex [^\w\s] -> " "; Regex \s+ -> " "; Trim.
//       public static string Normalize(string? value);
//
//       // Inputs are already-normalized strings.
//       // both empty -> 1.0; one empty -> 0.0; ordinal equal -> 1.0;
//       // either contains the other (ordinal substring) -> 0.9;
//       // else Jaccard over distinct ' '-separated tokens (intersection / union).
//       public static SimilarityScore ComputeSimilarity(string normalizedA, string normalizedB);
//
//       // true iff ComputeSimilarity(NormalizedArtist) >= threshold AND
//       //          ComputeSimilarity(NormalizedTitle)  >= threshold. Album is ignored.
//       // Any null argument -> ArgumentNullException.
//       public static bool IsMatch(TrackIdentity suggested, TrackIdentity candidate, SimilarityScore threshold);
//   }
//
// Parity source: src/server/Reco.Api/Services/TrackMatcher.cs (Normalize / Similarity / IsMatch).
public class TrackMatchingPolicyTests
{
    // ---------- Normalize ----------

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("\t\r\n", "")]
    [InlineData("Hello", "hello")]
    [InlineData("HEY JUDE", "hey jude")]
    [InlineData("  Hey   Jude  ", "hey jude")]
    [InlineData("AC/DC", "ac dc")]
    [InlineData("Guns N' Roses", "guns n roses")]
    [InlineData("Don't Stop Me Now!", "don t stop me now")]
    [InlineData("Song (Live) [2015 Remaster]", "song live 2015 remaster")]
    [InlineData("Tab\tSeparated\nLine", "tab separated line")]
    [InlineData("!!!", "")]
    [InlineData("Track_01", "track_01")]
    [InlineData("Beyoncé", "beyoncé")]
    [InlineData("Sigur Rós", "sigur rós")]
    [InlineData("ÉTÉ", "été")]
    [InlineData("Mr. Brightside", "mr brightside")]
    public void Normalize_MatchesTrackMatcherBehaviour(string? input, string expected)
    {
        TrackMatchingPolicy.Normalize(input).Should().Be(expected);
    }

    // ---------- ComputeSimilarity ----------

    [Fact]
    public void ComputeSimilarity_BothEmpty_ReturnsFull()
    {
        TrackMatchingPolicy.ComputeSimilarity("", "").Value.Should().Be(1.0);
    }

    [Fact]
    public void ComputeSimilarity_LeftEmpty_ReturnsZero()
    {
        TrackMatchingPolicy.ComputeSimilarity("", "hey jude").Value.Should().Be(0.0);
    }

    [Fact]
    public void ComputeSimilarity_RightEmpty_ReturnsZero()
    {
        TrackMatchingPolicy.ComputeSimilarity("hey jude", "").Value.Should().Be(0.0);
    }

    [Fact]
    public void ComputeSimilarity_Equal_ReturnsFull()
    {
        TrackMatchingPolicy.ComputeSimilarity("hey jude", "hey jude").Value.Should().Be(1.0);
    }

    [Fact]
    public void ComputeSimilarity_AContainsB_ReturnsPointNine()
    {
        TrackMatchingPolicy.ComputeSimilarity("hey jude remastered", "hey jude").Value.Should().Be(0.9);
    }

    [Fact]
    public void ComputeSimilarity_BContainsA_ReturnsPointNine()
    {
        TrackMatchingPolicy.ComputeSimilarity("hey jude", "hey jude remastered").Value.Should().Be(0.9);
    }

    [Fact]
    public void ComputeSimilarity_PartialTokenOverlap_ReturnsJaccard()
    {
        TrackMatchingPolicy.ComputeSimilarity("hello world", "hello there")
            .Value.Should().BeApproximately(1.0 / 3.0, 1e-12);
    }

    [Fact]
    public void ComputeSimilarity_NoTokenOverlap_ReturnsZero()
    {
        TrackMatchingPolicy.ComputeSimilarity("foo", "bar").Value.Should().Be(0.0);
    }

    [Theory]
    [InlineData("", "", 1.0)]
    [InlineData("abc", "", 0.0)]
    [InlineData("", "abc", 0.0)]
    [InlineData("the beatles", "the beatles", 1.0)]
    [InlineData("the beatles", "beatles", 0.9)]
    [InlineData("beatles", "the beatles", 0.9)]
    [InlineData("art", "heart", 0.9)]                       // ordinal substring, not token-based
    [InlineData("the beatles", "beatles the", 1.0)]         // same token set, different order
    [InlineData("hello world", "hello there", 1.0 / 3.0)]
    [InlineData("a b c", "c d", 0.25)]
    [InlineData("one two three four", "three four five six", 2.0 / 6.0)]
    [InlineData("la la la", "la x", 0.5)]                   // tokens are de-duplicated (set semantics)
    [InlineData("foo", "bar", 0.0)]
    [InlineData("radiohead", "rolling stones", 0.0)]
    public void ComputeSimilarity_MatchesTrackMatcherBehaviour(string a, string b, double expected)
    {
        TrackMatchingPolicy.ComputeSimilarity(a, b).Value.Should().BeApproximately(expected, 1e-12);
    }

    // ---------- IsMatch ----------

    private static readonly SimilarityScore DefaultThreshold = SimilarityScore.From(0.75);

    [Fact]
    public void IsMatch_ArtistAndTitlePass_ReturnsTrue()
    {
        var suggested = TrackIdentity.Create("Hey Jude", "The Beatles");
        var candidate = TrackIdentity.Create("Hey Jude (Remastered 2015)", "Beatles");

        TrackMatchingPolicy.IsMatch(suggested, candidate, DefaultThreshold).Should().BeTrue();
    }

    [Fact]
    public void IsMatch_ArtistFails_ReturnsFalse()
    {
        var suggested = TrackIdentity.Create("Hey Jude", "The Beatles");
        var candidate = TrackIdentity.Create("Hey Jude", "Wilson Pickett");

        TrackMatchingPolicy.IsMatch(suggested, candidate, DefaultThreshold).Should().BeFalse();
    }

    [Fact]
    public void IsMatch_TitleFails_ReturnsFalse()
    {
        var suggested = TrackIdentity.Create("Hey Jude", "The Beatles");
        var candidate = TrackIdentity.Create("Let It Be", "The Beatles");

        TrackMatchingPolicy.IsMatch(suggested, candidate, DefaultThreshold).Should().BeFalse();
    }

    [Fact]
    public void IsMatch_ScoreEqualToThreshold_ReturnsTrue()
    {
        var suggested = TrackIdentity.Create("Hey Jude", "The Beatles");
        var candidate = TrackIdentity.Create("Hey Jude Live", "Beatles");

        TrackMatchingPolicy.IsMatch(suggested, candidate, SimilarityScore.From(0.9)).Should().BeTrue();
    }

    [Fact]
    public void IsMatch_ScoreBelowFullThreshold_ReturnsFalse()
    {
        var suggested = TrackIdentity.Create("Hey Jude", "The Beatles");
        var candidate = TrackIdentity.Create("Hey Jude Live", "The Beatles");

        TrackMatchingPolicy.IsMatch(suggested, candidate, SimilarityScore.Full).Should().BeFalse();
    }

    [Fact]
    public void IsMatch_IgnoresAlbumAndCaseAndPunctuation()
    {
        var suggested = TrackIdentity.Create("DON'T STOP ME NOW!", "queen", "Jazz");
        var candidate = TrackIdentity.Create("Don't Stop Me Now", "Queen", "Greatest Hits");

        TrackMatchingPolicy.IsMatch(suggested, candidate, SimilarityScore.Full).Should().BeTrue();
    }

    [Theory]
    [InlineData("Hey Jude", "The Beatles", "Hey Jude", "The Beatles", 0.75, true)]
    [InlineData("Hey Jude", "The Beatles", "Hey Jude - Remastered", "Beatles", 0.75, true)]
    [InlineData("Paranoid Android", "Radiohead", "Paranoid Android", "Radiohead", 1.0, true)]
    [InlineData("Karma Police", "Radiohead", "Paranoid Android", "Radiohead", 0.75, false)]
    [InlineData("Hello World", "Some Band", "Hello There", "Some Band", 0.75, false)]
    [InlineData("Hello World", "Some Band", "Hello There", "Some Band", 0.3, true)]
    [InlineData("Wish You Were Here", "Pink Floyd", "Wish You Were Here", "Sparklehorse", 0.75, false)]
    [InlineData("Song", "Artist", "Song", "Artist", 0.0, true)]
    public void IsMatch_MatchesTrackMatcherBehaviour(
        string suggestedTitle, string suggestedArtist,
        string candidateTitle, string candidateArtist,
        double threshold, bool expected)
    {
        var suggested = TrackIdentity.Create(suggestedTitle, suggestedArtist);
        var candidate = TrackIdentity.Create(candidateTitle, candidateArtist);

        TrackMatchingPolicy.IsMatch(suggested, candidate, SimilarityScore.From(threshold)).Should().Be(expected);
    }

    [Fact]
    public void IsMatch_NullSuggested_ThrowsArgumentNullException()
    {
        var candidate = TrackIdentity.Create("Hey Jude", "The Beatles");

        Action act = () => TrackMatchingPolicy.IsMatch(null!, candidate, DefaultThreshold);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void IsMatch_NullCandidate_ThrowsArgumentNullException()
    {
        var suggested = TrackIdentity.Create("Hey Jude", "The Beatles");

        Action act = () => TrackMatchingPolicy.IsMatch(suggested, null!, DefaultThreshold);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void IsMatch_NullThreshold_ThrowsArgumentNullException()
    {
        var track = TrackIdentity.Create("Hey Jude", "The Beatles");

        Action act = () => TrackMatchingPolicy.IsMatch(track, track, null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
