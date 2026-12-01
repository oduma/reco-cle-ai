// Contract under test (Sub-Issue #32): LlmRecommendationResult(string Narrative, IReadOnlyList<TrackIdentity> Tracks).
using Reco.Application.LibraryIntegration.Models;
using Reco.Domain.Recommendations;

namespace Reco.Application.Tests.Models;

public class LlmRecommendationResultTests
{
    private static readonly IReadOnlyList<TrackIdentity> Tracks =
    [
        TrackIdentity.Create("Teardrop", "Massive Attack"),
        TrackIdentity.Create("Roads", "Portishead", "Dummy"),
    ];

    [Fact]
    public void Constructor_RoundTripsNarrativeAndTracksInProviderOrder()
    {
        var result = new LlmRecommendationResult("Try these.", Tracks);

        result.Narrative.Should().Be("Try these.");
        result.Tracks.Should().BeSameAs(Tracks);
        result.Tracks.Select(t => t.Title).Should().ContainInOrder("Teardrop", "Roads");
    }

    [Fact]
    public void Constructor_AllowsTheDegradedEmptyAnswer()
    {
        var result = new LlmRecommendationResult(string.Empty, []);

        result.Narrative.Should().BeEmpty();
        result.Tracks.Should().BeEmpty();
    }

    [Fact]
    public void Results_SharingTheSameValues_AreEqual()
    {
        var left = new LlmRecommendationResult("n", Tracks);
        var right = new LlmRecommendationResult("n", Tracks);

        left.Should().Be(right);
        left.GetHashCode().Should().Be(right.GetHashCode());
    }

    [Fact]
    public void Results_WithDifferentNarratives_AreNotEqual()
    {
        new LlmRecommendationResult("a", Tracks).Should().NotBe(new LlmRecommendationResult("b", Tracks));
    }
}
