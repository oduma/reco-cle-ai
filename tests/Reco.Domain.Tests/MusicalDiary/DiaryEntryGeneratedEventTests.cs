using Reco.Domain.Common;
using Reco.Domain.MusicalDiary;
using Reco.Domain.MusicalDiary.Events;

namespace Reco.Domain.Tests.MusicalDiary;

// Contract (Reco.Domain.MusicalDiary.Events):
//   public sealed record DiaryEntryGeneratedEvent(
//       DiaryDate Date,
//       bool WasForcedRegeneration,
//       DateTimeOffset OccurredOn) : IDomainEvent;
public class DiaryEntryGeneratedEventTests
{
    private static readonly DiaryDate Date = DiaryDate.Parse("2026-06-02");
    private static readonly DateTimeOffset OccurredOn = new(2026, 6, 3, 9, 15, 0, TimeSpan.Zero);

    [Fact]
    public void Constructor_RoundTripsProperties()
    {
        var evt = new DiaryEntryGeneratedEvent(Date, true, OccurredOn);

        evt.Date.Should().BeSameAs(Date);
        evt.WasForcedRegeneration.Should().BeTrue();
        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void ImplementsIDomainEvent()
    {
        IDomainEvent evt = new DiaryEntryGeneratedEvent(Date, false, OccurredOn);

        evt.OccurredOn.Should().Be(OccurredOn);
    }

    [Fact]
    public void RecordEquality_UsesValueEqualityOfDate()
    {
        var a = new DiaryEntryGeneratedEvent(Date, false, OccurredOn);
        var b = new DiaryEntryGeneratedEvent(DiaryDate.Parse("2026-06-02"), false, OccurredOn);

        a.Should().Be(b);
        a.Should().NotBe(a with { WasForcedRegeneration = true });
    }

    [Fact]
    public void IsSealed()
    {
        typeof(DiaryEntryGeneratedEvent).IsSealed.Should().BeTrue();
    }
}
