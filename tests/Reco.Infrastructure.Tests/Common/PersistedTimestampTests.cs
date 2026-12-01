// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issues #41/#42, Epic #2): Reco.Infrastructure.Common.PersistedTimestamp
//
//   Format   → round-trip "O" UTC text.
//   Parse    → ISO 8601 (offset honoured, no offset = UTC), normalised to UTC; unparsable → UnixEpoch.
//   TryParse → same parsing, but reports unparsable values (SQLite DATE() → NULL) instead of mapping them.
// ─────────────────────────────────────────────────────────────────────────────

using Reco.Infrastructure.Common;

namespace Reco.Infrastructure.Tests.Common;

public sealed class PersistedTimestampTests
{
    private static readonly DateTimeOffset Utc = new(2026, 12, 1, 10, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Format_WritesRoundTripUtc()
    {
        PersistedTimestamp.Format(Utc.ToOffset(TimeSpan.FromHours(2))).Should().Be("2026-12-01T10:30:00.0000000Z");
    }

    [Theory]
    [InlineData("2026-12-01T10:30:00.0000000Z")]
    [InlineData("2026-12-01T12:30:00+02:00")]
    [InlineData("2026-12-01 10:30:00")]
    public void TryParse_AcceptsStoredForms_AndNormalisesToUtc(string stored)
    {
        PersistedTimestamp.TryParse(stored, out var parsed).Should().BeTrue();

        parsed.Should().Be(Utc);
        parsed.Offset.Should().Be(TimeSpan.Zero);
        PersistedTimestamp.Parse(stored).Should().Be(Utc);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-timestamp")]
    public void UnparsableValues_AreReported_OrMappedToTheEpoch(string? stored)
    {
        PersistedTimestamp.TryParse(stored, out _).Should().BeFalse();
        PersistedTimestamp.Parse(stored).Should().Be(DateTimeOffset.UnixEpoch);
    }
}
