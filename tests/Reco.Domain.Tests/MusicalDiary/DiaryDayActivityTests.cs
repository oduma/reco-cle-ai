using Reco.Domain.Common;
using Reco.Domain.MusicalDiary;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.MusicalDiary;

// Contract (Reco.Domain.MusicalDiary):
//   public sealed class DiaryDayActivity : ValueObject
//   {
//       // date null -> ArgumentNullException; prompts null or empty -> DomainException.
//       // The prompts are defensively copied (order preserved).
//       public static DiaryDayActivity Create(DiaryDate date, IEnumerable<DiaryPromptRecord>? prompts);
//       public DiaryDate                         Date    { get; }
//       public IReadOnlyList<DiaryPromptRecord>  Prompts { get; }
//   }
//   Equality components: Date, then each prompt in order.
public class DiaryDayActivityTests
{
    private static readonly DiaryDate Date = DiaryDate.Parse("2026-06-02");
    private static readonly DateTimeOffset Ts = new(2026, 6, 2, 9, 0, 0, TimeSpan.Zero);

    private static DiaryPromptRecord Prompt(string text, int minute = 0) =>
        DiaryPromptRecord.Create(text, Mood.Normal, Ts.AddMinutes(minute));

    [Fact]
    public void Create_RoundTripsDateAndPromptsInOrder()
    {
        var p1 = Prompt("morning coffee", 0);
        var p2 = Prompt("late-night synth", 600);

        var activity = DiaryDayActivity.Create(Date, [p1, p2]);

        activity.Date.Should().BeSameAs(Date);
        activity.Prompts.Should().Equal(p1, p2);
    }

    [Fact]
    public void Create_NullPrompts_ThrowsDomainException()
    {
        Action act = () => DiaryDayActivity.Create(Date, null);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_EmptyPrompts_ThrowsDomainException()
    {
        Action act = () => DiaryDayActivity.Create(Date, []);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_NullDate_ThrowsArgumentNullException()
    {
        Action act = () => DiaryDayActivity.Create(null!, [Prompt("x")]);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_MutatingSourceList_DoesNotChangeActivity()
    {
        var source = new List<DiaryPromptRecord> { Prompt("one") };
        var activity = DiaryDayActivity.Create(Date, source);

        source.Add(Prompt("two"));
        source.Clear();

        activity.Prompts.Should().ContainSingle().Which.Prompt.Should().Be("one");
    }

    [Fact]
    public void Equality_SameDateAndPrompts_AreEqual()
    {
        var a = DiaryDayActivity.Create(Date, [Prompt("one"), Prompt("two", 1)]);
        var b = DiaryDayActivity.Create(DiaryDate.Parse("2026-06-02"), [Prompt("one"), Prompt("two", 1)]);
        var c = DiaryDayActivity.Create(Date, [Prompt("one")]);

        (a == b).Should().BeTrue();
        (a != c).Should().BeTrue();
    }
}
