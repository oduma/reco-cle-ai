// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #34, Epic #6):
//
//   namespace Reco.Infrastructure.Time;
//   internal sealed class SystemDateTimeProvider : IDateTimeProvider
//   {
//       public DateTimeOffset UtcNow   => DateTimeOffset.UtcNow;
//       public DateOnly       UtcToday => DateOnly.FromDateTime(UtcNow.UtcDateTime);
//   }
// ─────────────────────────────────────────────────────────────────────────────

using Reco.Application.Common.Abstractions;
using Reco.Infrastructure.Time;

namespace Reco.Infrastructure.Tests.Time;

public sealed class SystemDateTimeProviderTests
{
    private readonly IDateTimeProvider _sut = new SystemDateTimeProvider();

    [Fact]
    public void UtcNow_IsCloseToTheSystemClock_WithZeroOffset()
    {
        var before = DateTimeOffset.UtcNow;

        var now = _sut.UtcNow;

        var after = DateTimeOffset.UtcNow;
        now.Offset.Should().Be(TimeSpan.Zero);
        now.Should().BeOnOrAfter(before.AddSeconds(-5)).And.BeOnOrBefore(after.AddSeconds(5));
        now.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void UtcNow_AdvancesBetweenCalls()
    {
        var first = _sut.UtcNow;
        var second = _sut.UtcNow;

        second.Should().BeOnOrAfter(first);
    }

    [Fact]
    public void UtcToday_MatchesTheCurrentUtcDate()
    {
        // Tolerate a midnight rollover between the two reference samples.
        var before = DateOnly.FromDateTime(DateTime.UtcNow);

        var today = _sut.UtcToday;

        var after = DateOnly.FromDateTime(DateTime.UtcNow);
        today.Should().BeOneOf(before, after);
    }
}
