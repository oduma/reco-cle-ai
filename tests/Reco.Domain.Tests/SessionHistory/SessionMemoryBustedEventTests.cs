using Reco.Domain.Common;
using Reco.Domain.SessionHistory.Events;

namespace Reco.Domain.Tests.SessionHistory;

// Contract (Reco.Domain.SessionHistory.Events):
//   public sealed record SessionMemoryBustedEvent(string PromptSetName, DateTimeOffset OccurredOn) : IDomainEvent;
public class SessionMemoryBustedEventTests
{
    private static readonly DateTimeOffset OccurredOn = new(2026, 6, 3, 9, 15, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_RoundTripsProperties()
    {
        var evt = new SessionMemoryBustedEvent("Jazz", OccurredOn);

        evt.PromptSetName.Should().Be("Jazz");
        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void ImplementsIDomainEvent()
    {
        IDomainEvent evt = new SessionMemoryBustedEvent("Jazz", OccurredOn);

        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void RecordEquality_FollowsValues()
    {
        var a = new SessionMemoryBustedEvent("Jazz", OccurredOn);

        a.Should().Be(new SessionMemoryBustedEvent("Jazz", OccurredOn));
        a.Should().NotBe(a with { PromptSetName = "Default" });
    }

    [Fact]
    public void IsSealed()
    {
        typeof(SessionMemoryBustedEvent).IsSealed.Should().BeTrue();
    }
}
