using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;
using Reco.Domain.SettingsAndPrompts.Events;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts.Events):
//   public sealed record SettingUpdatedEvent(SettingKey Key, string Value, DateTimeOffset OccurredOn) : IDomainEvent;
public class SettingUpdatedEventTests
{
    private static readonly DateTimeOffset OccurredOn = new(2026, 6, 3, 9, 15, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_RoundTripsProperties()
    {
        var key = SettingKey.Create("SESSION_MEMORY_SIZE");

        var evt = new SettingUpdatedEvent(key, "30", OccurredOn);

        evt.Key.Should().BeSameAs(key);
        evt.Value.Should().Be("30");
        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void ImplementsIDomainEvent()
    {
        IDomainEvent evt = new SettingUpdatedEvent(SettingKey.Create("X"), "", OccurredOn);

        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void RecordEquality_UsesCaseInsensitiveKey()
    {
        var a = new SettingUpdatedEvent(SettingKey.Create("SESSION_MEMORY_SIZE"), "30", OccurredOn);
        var b = new SettingUpdatedEvent(SettingKey.Create("session_memory_size"), "30", OccurredOn);

        a.Should().Be(b);
        a.Should().NotBe(a with { Value = "31" });
    }

    [Fact]
    public void IsSealed()
    {
        typeof(SettingUpdatedEvent).IsSealed.Should().BeTrue();
    }
}
