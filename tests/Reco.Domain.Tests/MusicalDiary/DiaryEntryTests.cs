using Reco.Domain.Common;
using Reco.Domain.MusicalDiary;
using Reco.Domain.MusicalDiary.Events;

namespace Reco.Domain.Tests.MusicalDiary;

// Contract (Reco.Domain.MusicalDiary):
//   public sealed class DiaryEntry : AggregateRoot<DiaryDate>   // Id == Date
//   {
//       // date null -> ArgumentNullException; date >= utcToday -> DomainException (past-date rule);
//       // content null/blank -> DomainException (trimmed otherwise).
//       // Raises one DiaryEntryGeneratedEvent(date, wasForcedRegeneration, createdAt).
//       public static DiaryEntry Create(DiaryDate date, string? content, DateOnly utcToday,
//           DateTimeOffset createdAt, bool wasForcedRegeneration);
//       public DiaryDate      Date      { get; }
//       public string         Content   { get; }
//       public DateTimeOffset CreatedAt { get; }
//   }
//
// Event (Reco.Domain.MusicalDiary.Events):
//   public sealed record DiaryEntryGeneratedEvent(DiaryDate Date, bool WasForcedRegeneration,
//       DateTimeOffset OccurredOn) : IDomainEvent;
public class DiaryEntryTests
{
    private static readonly DateOnly Today = new(2026, 6, 3);
    private static readonly DiaryDate Yesterday = DiaryDate.From(Today.AddDays(-1));
    private static readonly DateTimeOffset CreatedAt = new(2026, 6, 3, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_PastDate_SetsFieldsAndRaisesOneEvent(bool forced)
    {
        var entry = DiaryEntry.Create(Yesterday, "  Today I chased the rain.  ", Today, CreatedAt, forced);

        entry.Id.Should().Be(Yesterday);
        entry.Date.Should().Be(Yesterday);
        entry.Content.Should().Be("Today I chased the rain.");
        entry.CreatedAt.Should().Be(CreatedAt);
        entry.DomainEvents.Should().ContainSingle()
            .Which.Should().Be(new DiaryEntryGeneratedEvent(Yesterday, forced, CreatedAt));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Create_TodayOrFuture_ThrowsDomainException(int offsetDays)
    {
        var date = DiaryDate.From(Today.AddDays(offsetDays));

        Action act = () => DiaryEntry.Create(date, "content", Today, CreatedAt, false);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \n\t ")]
    public void Create_BlankContent_ThrowsDomainException(string? content)
    {
        Action act = () => DiaryEntry.Create(Yesterday, content, Today, CreatedAt, false);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_NullDate_ThrowsArgumentNullException()
    {
        Action act = () => DiaryEntry.Create(null!, "content", Today, CreatedAt, false);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void IsAggregateRootKeyedByDiaryDate()
    {
        var entry = DiaryEntry.Create(Yesterday, "content", Today, CreatedAt, false);

        entry.Should().BeAssignableTo<AggregateRoot<DiaryDate>>();
    }

    [Fact]
    public void ClearDomainEvents_EmptiesEvents()
    {
        var entry = DiaryEntry.Create(Yesterday, "content", Today, CreatedAt, true);

        entry.ClearDomainEvents();

        entry.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Restore_SetsFieldsTrimsContentAndRaisesNoEvents()
    {
        var entry = DiaryEntry.Restore(Yesterday, "  Today I chased the rain.  ", CreatedAt);

        entry.Id.Should().Be(Yesterday);
        entry.Date.Should().Be(Yesterday);
        entry.Content.Should().Be("Today I chased the rain.");
        entry.CreatedAt.Should().Be(CreatedAt);
        entry.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Restore_NullDate_ThrowsArgumentNullException()
    {
        Action act = () => DiaryEntry.Restore(null!, "content", CreatedAt);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Restore_BlankContent_ThrowsDomainException(string? content)
    {
        Action act = () => DiaryEntry.Restore(Yesterday, content, CreatedAt);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Restore_TodayOrFuture_IsAcceptedWithoutClockCheck(int offsetDays)
    {
        var date = DiaryDate.From(Today.AddDays(offsetDays));

        var entry = DiaryEntry.Restore(date, "content", CreatedAt);

        entry.Date.Should().Be(date);
        entry.DomainEvents.Should().BeEmpty();
    }
}
