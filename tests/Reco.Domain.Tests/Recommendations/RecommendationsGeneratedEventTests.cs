using Reco.Domain.Common;
using Reco.Domain.Recommendations;
using Reco.Domain.Recommendations.Events;

namespace Reco.Domain.Tests.Recommendations;

// Contract (Reco.Domain.Recommendations.Events):
//   public sealed record RecommendationsGeneratedEvent(
//       string PromptSetName,
//       ProviderPreference ProviderUsed,
//       int TrackCount,
//       int AiReplyId,
//       DateTimeOffset OccurredOn) : IDomainEvent;
public class RecommendationsGeneratedEventTests
{
    private static readonly DateTimeOffset OccurredOn = new(2026, 6, 3, 9, 15, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_RoundTripsProperties()
    {
        var evt = new RecommendationsGeneratedEvent("Default", ProviderPreference.InnerShout, 12, 99, OccurredOn);

        evt.PromptSetName.Should().Be("Default");
        evt.ProviderUsed.Should().BeSameAs(ProviderPreference.InnerShout);
        evt.TrackCount.Should().Be(12);
        evt.AiReplyId.Should().Be(99);
        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void ImplementsIDomainEvent()
    {
        IDomainEvent evt = new RecommendationsGeneratedEvent("Default", ProviderPreference.Gemini, 10, 1, OccurredOn);

        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void RecordEquality_SameValues_AreEqual()
    {
        var a = new RecommendationsGeneratedEvent("Jazz", ProviderPreference.Gemini, 10, 5, OccurredOn);
        var b = new RecommendationsGeneratedEvent("Jazz", ProviderPreference.From("gemini"), 10, 5, OccurredOn);

        a.Should().Be(b);
    }

    [Fact]
    public void RecordEquality_DifferentProvider_AreNotEqual()
    {
        var a = new RecommendationsGeneratedEvent("Jazz", ProviderPreference.Gemini, 10, 5, OccurredOn);
        var b = a with { ProviderUsed = ProviderPreference.InnerWhisper };

        a.Should().NotBe(b);
    }

    [Fact]
    public void IsSealed()
    {
        typeof(RecommendationsGeneratedEvent).IsSealed.Should().BeTrue();
    }
}
