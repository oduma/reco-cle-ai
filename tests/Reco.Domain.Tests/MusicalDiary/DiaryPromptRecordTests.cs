using Reco.Domain.Common;
using Reco.Domain.MusicalDiary;
using Reco.Domain.Recommendations;

namespace Reco.Domain.Tests.MusicalDiary;

// Contract (Reco.Domain.MusicalDiary):
//   public sealed class DiaryPromptRecord : ValueObject
//   {
//       // prompt null/blank -> DomainException (trimmed otherwise); mood null -> DomainException.
//       public static DiaryPromptRecord Create(string? prompt, Mood? mood, DateTimeOffset timestamp);
//       public string         Prompt    { get; }
//       public Mood           Mood      { get; }
//       public DateTimeOffset Timestamp { get; }
//   }
//   Equality components: Prompt, Mood, Timestamp.
public class DiaryPromptRecordTests
{
    private static readonly DateTimeOffset Ts = new(2026, 6, 2, 21, 5, 0, TimeSpan.FromHours(2));

    [Fact]
    public void Create_TrimsPromptAndRoundTrips()
    {
        var record = DiaryPromptRecord.Create("  rainy night jazz \n", Mood.Noir, Ts);

        record.Prompt.Should().Be("rainy night jazz");
        record.Mood.Should().BeSameAs(Mood.Noir);
        record.Timestamp.Should().Be(Ts);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \t ")]
    public void Create_BlankPrompt_ThrowsDomainException(string? prompt)
    {
        Action act = () => DiaryPromptRecord.Create(prompt, Mood.Normal, Ts);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_NullMood_ThrowsDomainException()
    {
        Action act = () => DiaryPromptRecord.Create("jazz", null, Ts);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        var a = DiaryPromptRecord.Create("jazz", Mood.Poetic, Ts);
        var b = DiaryPromptRecord.Create(" jazz ", Mood.From("poetic"), Ts);

        (a == b).Should().BeTrue();
        (a != DiaryPromptRecord.Create("jazz", Mood.Normal, Ts)).Should().BeTrue();
    }
}
