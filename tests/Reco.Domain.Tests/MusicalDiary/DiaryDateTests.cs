using Reco.Domain.Common;
using Reco.Domain.MusicalDiary;

namespace Reco.Domain.Tests.MusicalDiary;

// Contract (Reco.Domain.MusicalDiary):
//   public sealed class DiaryDate : ValueObject
//   {
//       public static DiaryDate From(DateOnly date);
//       // Strict DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None);
//       // null/empty/malformed -> DomainException.
//       public static DiaryDate Parse(string? value);
//       // Same rule, non-throwing: false + null on null/empty/malformed.
//       public static bool TryParse(string? value, out DiaryDate? date);
//
//       public DateOnly Date  { get; }
//       public string   Value { get; }   // Date formatted "yyyy-MM-dd", invariant culture (zero-padded)
//       public override string ToString(); // == Value
//
//       public bool IsPastDate(DateOnly utcToday);       // Date < utcToday
//       public void EnsureIsPastDate(DateOnly utcToday); // Date >= utcToday -> DomainException
//   }
//   Equality component: Date.
public class DiaryDateTests
{
    private static readonly DateOnly Today = new(2026, 6, 3);

    [Fact]
    public void Parse_ValidIsoDate_SetsDateAndValue()
    {
        var date = DiaryDate.Parse("2026-01-05");

        date.Date.Should().Be(new DateOnly(2026, 1, 5));
        date.Value.Should().Be("2026-01-05");
        date.ToString().Should().Be("2026-01-05");
    }

    [Theory]
    [InlineData("2026-1-5")]
    [InlineData("2026/01/05")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("2026-02-30")]
    [InlineData("05-01-2026")]
    [InlineData("2026-01-05T00:00:00")]
    [InlineData(null)]
    public void Parse_Malformed_ThrowsDomainException(string? value)
    {
        Action act = () => DiaryDate.Parse(value);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void TryParse_Valid_ReturnsTrueWithDate()
    {
        var ok = DiaryDate.TryParse("2025-12-31", out var date);

        ok.Should().BeTrue();
        date!.Date.Should().Be(new DateOnly(2025, 12, 31));
    }

    [Theory]
    [InlineData("2026-1-5")]
    [InlineData("2026/01/05")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData(null)]
    public void TryParse_Malformed_ReturnsFalseWithNull(string? value)
    {
        var ok = DiaryDate.TryParse(value, out var date);

        ok.Should().BeFalse();
        date.Should().BeNull();
    }

    [Fact]
    public void From_ZeroPadsValue()
    {
        DiaryDate.From(new DateOnly(987, 3, 4)).Value.Should().Be("0987-03-04");
        DiaryDate.From(new DateOnly(2026, 11, 9)).Value.Should().Be("2026-11-09");
    }

    [Fact]
    public void Value_IsCultureInvariant()
    {
        var original = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("ar-SA");

            DiaryDate.From(new DateOnly(2026, 6, 3)).Value.Should().Be("2026-06-03");
            DiaryDate.Parse("2026-06-03").Date.Should().Be(new DateOnly(2026, 6, 3));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public void IsPastDate_RelativeToToday(int offsetDays, bool expected)
    {
        DiaryDate.From(Today.AddDays(offsetDays)).IsPastDate(Today).Should().Be(expected);
    }

    [Fact]
    public void EnsureIsPastDate_Yesterday_DoesNotThrow()
    {
        Action act = () => DiaryDate.From(Today.AddDays(-1)).EnsureIsPastDate(Today);

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(365)]
    public void EnsureIsPastDate_TodayOrFuture_ThrowsDomainException(int offsetDays)
    {
        Action act = () => DiaryDate.From(Today.AddDays(offsetDays)).EnsureIsPastDate(Today);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Equality_SameDate_AreEqual()
    {
        (DiaryDate.Parse("2026-06-01") == DiaryDate.From(new DateOnly(2026, 6, 1))).Should().BeTrue();
        (DiaryDate.Parse("2026-06-01") != DiaryDate.Parse("2026-06-02")).Should().BeTrue();
        DiaryDate.Parse("2026-06-01").GetHashCode().Should().Be(DiaryDate.Parse("2026-06-01").GetHashCode());
    }
}
