using System.Globalization;
using ConCal.Llm.Resilience;

namespace ConCal.Tests.Llm.Resilience;

/// <summary>Issue #120 / Epic #96 FR-7.4, AC-11: <c>Retry-After</c> delta-seconds and HTTP-date parsing.</summary>
public class RetryAfterParserTests
{
    private const int MaxMs = 60000;
    private static readonly DateTimeOffset Now = new(2026, 10, 21, 7, 28, 0, TimeSpan.Zero);

    private static string HttpDate(DateTimeOffset value) => value.ToString("r", CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("12", 12)]
    [InlineData("0", 0)]
    [InlineData("60", 60)]
    [InlineData("999999", 60)]
    public void DeltaSeconds_AreParsed_AndClampedToMax(string raw, int expectedSeconds)
    {
        RetryAfterParser.Parse(raw, Now, MaxMs).Should().Be(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Fact]
    public void DeltaSeconds_ClampUsesSuppliedMax()
    {
        RetryAfterParser.Parse("12", Now, 5000).Should().Be(TimeSpan.FromSeconds(5));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-5")]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("Wed, 99 Oct 2026 07:28:00 GMT")]
    public void AbsentNegativeOrGarbage_ReturnsNull(string? raw)
    {
        RetryAfterParser.Parse(raw, Now, MaxMs).Should().BeNull();
    }

    [Fact]
    public void HttpDate_InTheFuture_IsDeltaFromNow()
    {
        RetryAfterParser.Parse(HttpDate(Now.AddSeconds(30)), Now, MaxMs).Should().Be(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void HttpDate_SpecExample_IsRelativeToNow()
    {
        RetryAfterParser.Parse("Wed, 21 Oct 2026 07:28:45 GMT", Now, MaxMs).Should().Be(TimeSpan.FromSeconds(45));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    [InlineData(-86400)]
    public void HttpDate_NowOrInThePast_IsZero(int offsetSeconds)
    {
        RetryAfterParser.Parse(HttpDate(Now.AddSeconds(offsetSeconds)), Now, MaxMs).Should().Be(TimeSpan.Zero);
    }

    [Theory]
    [InlineData(3600)]
    [InlineData(315360000)]
    public void HttpDate_FarInTheFuture_IsClampedToMax(int offsetSeconds)
    {
        RetryAfterParser.Parse(HttpDate(Now.AddSeconds(offsetSeconds)), Now, MaxMs).Should().Be(TimeSpan.FromMilliseconds(MaxMs));
    }
}
