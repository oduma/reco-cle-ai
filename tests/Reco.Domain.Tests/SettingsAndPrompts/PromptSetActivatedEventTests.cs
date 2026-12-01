using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;
using Reco.Domain.SettingsAndPrompts.Events;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts.Events):
//   public sealed record PromptSetActivatedEvent(int PromptSetId, PromptSetName Name, DateTimeOffset OccurredOn)
//       : IDomainEvent;
public class PromptSetActivatedEventTests
{
    private static readonly DateTimeOffset OccurredOn = new(2026, 6, 3, 9, 15, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_RoundTripsProperties()
    {
        var evt = new PromptSetActivatedEvent(7, PromptSetName.Default, OccurredOn);

        evt.PromptSetId.Should().Be(7);
        evt.Name.Should().BeSameAs(PromptSetName.Default);
        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void ImplementsIDomainEvent()
    {
        IDomainEvent evt = new PromptSetActivatedEvent(7, PromptSetName.Default, OccurredOn);

        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void RecordEquality_FollowsValues()
    {
        var a = new PromptSetActivatedEvent(7, PromptSetName.Create("Jazz"), OccurredOn);

        a.Should().Be(new PromptSetActivatedEvent(7, PromptSetName.Create("JAZZ"), OccurredOn));
        a.Should().NotBe(a with { PromptSetId = 8 });
    }

    [Fact]
    public void IsSealed()
    {
        typeof(PromptSetActivatedEvent).IsSealed.Should().BeTrue();
    }
}
