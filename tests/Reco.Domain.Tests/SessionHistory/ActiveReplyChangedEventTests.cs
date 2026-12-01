using Reco.Domain.Common;
using Reco.Domain.SessionHistory.Events;

namespace Reco.Domain.Tests.SessionHistory;

// Contract (Reco.Domain.SessionHistory.Events):
//   public sealed record ActiveReplyChangedEvent(
//       string PromptSetName,
//       int? PreviousReplyId,
//       int? ActiveReplyId,
//       DateTimeOffset OccurredOn) : IDomainEvent;
public class ActiveReplyChangedEventTests
{
    private static readonly DateTimeOffset OccurredOn = new(2026, 6, 3, 9, 15, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_RoundTripsProperties()
    {
        var evt = new ActiveReplyChangedEvent("Default", 3, null, OccurredOn);

        evt.PromptSetName.Should().Be("Default");
        evt.PreviousReplyId.Should().Be(3);
        evt.ActiveReplyId.Should().BeNull();
        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void ImplementsIDomainEvent()
    {
        IDomainEvent evt = new ActiveReplyChangedEvent("Default", null, 1, OccurredOn);

        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void RecordEquality_FollowsValues()
    {
        var a = new ActiveReplyChangedEvent("Default", null, 1, OccurredOn);

        a.Should().Be(new ActiveReplyChangedEvent("Default", null, 1, OccurredOn));
        a.Should().NotBe(a with { ActiveReplyId = 2 });
    }

    [Fact]
    public void IsSealed()
    {
        typeof(ActiveReplyChangedEvent).IsSealed.Should().BeTrue();
    }
}
