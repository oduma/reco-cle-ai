using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;
using Reco.Domain.SettingsAndPrompts.Events;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts.Events):
//   public sealed record PromptSetUpdatedEvent(
//       int PromptSetId,
//       PromptSetName PreviousName,   // lets handlers re-tag session_events / ACTIVE_PROMPT_SET_NAME on rename
//       PromptSetName Name,
//       bool UseSession,
//       DateTimeOffset OccurredOn) : IDomainEvent;
public class PromptSetUpdatedEventTests
{
    private static readonly DateTimeOffset OccurredOn = new(2026, 6, 3, 9, 15, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_RoundTripsProperties()
    {
        var previous = PromptSetName.Create("Jazz");
        var name = PromptSetName.Create("Bebop");

        var evt = new PromptSetUpdatedEvent(4, previous, name, false, OccurredOn);

        evt.PromptSetId.Should().Be(4);
        evt.PreviousName.Should().BeSameAs(previous);
        evt.Name.Should().BeSameAs(name);
        evt.UseSession.Should().BeFalse();
        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void ImplementsIDomainEvent()
    {
        IDomainEvent evt = new PromptSetUpdatedEvent(1, PromptSetName.Default, PromptSetName.Default, true, OccurredOn);

        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void RecordEquality_FollowsValues()
    {
        var a = new PromptSetUpdatedEvent(1, PromptSetName.Create("A"), PromptSetName.Create("B"), true, OccurredOn);
        var b = new PromptSetUpdatedEvent(1, PromptSetName.Create("a"), PromptSetName.Create("b"), true, OccurredOn);

        a.Should().Be(b);
        a.Should().NotBe(a with { UseSession = false });
    }

    [Fact]
    public void IsSealed()
    {
        typeof(PromptSetUpdatedEvent).IsSealed.Should().BeTrue();
    }
}
