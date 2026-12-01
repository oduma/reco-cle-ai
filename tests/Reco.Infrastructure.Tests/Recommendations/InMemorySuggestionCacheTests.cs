// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #51, Epic #3 FR-3.4, AC-6):
//
//   internal sealed class InMemorySuggestionCache(IDateTimeProvider clock) : ISuggestionCache  (Singleton)
//
//   * Thread-safe ConcurrentDictionary<string, DateTimeOffset> of expiry instants keyed by
//     TrackIdentity.CacheKey (case-, punctuation- and album-insensitive).
//   * Time comes from IDateTimeProvider only.
//   * WasRecentlySuggested: true only while expiresAt > now; an expired entry is removed on read.
//   * MarkAsSuggested: evicts every expired entry (expiresAt <= now), then stores now + max(ttl, 0), so a
//     TTL of zero or less expires immediately. Re-marking refreshes the expiry.
// ─────────────────────────────────────────────────────────────────────────────

using Reco.Application.Common.Abstractions;
using Reco.Domain.Recommendations;
using Reco.Infrastructure.Recommendations;

namespace Reco.Infrastructure.Tests.Recommendations;

public sealed class InMemorySuggestionCacheTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Hour = TimeSpan.FromMinutes(60);

    private readonly FakeClock _clock = new(Start);
    private readonly InMemorySuggestionCache _cache;

    public InMemorySuggestionCacheTests()
    {
        _cache = new InMemorySuggestionCache(_clock);
    }

    private static TrackIdentity Track(string title, string artist = "Queen", string? album = null) =>
        TrackIdentity.Create(title, artist, album);

    [Fact]
    public void Constructor_RejectsANullClock()
    {
        ((Action)(() => _ = new InMemorySuggestionCache(null!))).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Members_RejectNullArguments()
    {
        ((Action)(() => _cache.WasRecentlySuggested(null!))).Should().Throw<ArgumentNullException>();
        ((Action)(() => _cache.MarkAsSuggested(null!, Hour))).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AnUnmarkedTrack_WasNotRecentlySuggested()
    {
        _cache.WasRecentlySuggested(Track("Bohemian Rhapsody")).Should().BeFalse();
        _cache.Count.Should().Be(0);
    }

    [Fact]
    public void AMarkedTrack_WasRecentlySuggested_IgnoringCasePunctuationWhitespaceAndAlbum()
    {
        _cache.MarkAsSuggested([Track("Don't Stop Me Now", "Queen", "Jazz")], Hour);

        _cache.WasRecentlySuggested(Track("Don't Stop Me Now")).Should().BeTrue();
        _cache.WasRecentlySuggested(Track("  DON'T   stop me now!!! ", "QUEEN", "Live Killers")).Should().BeTrue();
        _cache.WasRecentlySuggested(Track("don t stop me now", "queen.")).Should().BeTrue();
        _cache.WasRecentlySuggested(Track("Don't Stop Me Now", "Queen + Adam Lambert")).Should().BeFalse();
        _cache.WasRecentlySuggested(Track("Bohemian Rhapsody")).Should().BeFalse();
    }

    [Fact]
    public void MarkAsSuggested_WithAnEmptySequence_StoresNothing()
    {
        _cache.MarkAsSuggested([], Hour);

        _cache.Count.Should().Be(0);
    }

    [Fact]
    public void MarkAsSuggested_StoresOneEntryPerCacheKey()
    {
        _cache.MarkAsSuggested([Track("A"), Track("a!"), Track("B")], Hour);

        _cache.Count.Should().Be(2);
    }

    [Fact]
    public void TheCallerSuppliedTimeToLive_IsRespected_UpToButExcludingTheExpiryInstant()
    {
        _cache.MarkAsSuggested([Track("A")], TimeSpan.FromMinutes(5));

        _clock.UtcNow = Start.AddMinutes(5).AddTicks(-1);
        _cache.WasRecentlySuggested(Track("A")).Should().BeTrue();

        _clock.UtcNow = Start.AddMinutes(5);
        _cache.WasRecentlySuggested(Track("A")).Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-60)]
    public void ATimeToLiveOfZeroOrLess_ExpiresImmediately(int minutes)
    {
        _cache.MarkAsSuggested([Track("A")], TimeSpan.FromMinutes(minutes));

        _cache.WasRecentlySuggested(Track("A")).Should().BeFalse();
    }

    [Fact]
    public void ReadingAnExpiredEntry_EvictsIt()
    {
        _cache.MarkAsSuggested([Track("A")], Hour);
        _clock.UtcNow = Start + Hour;

        _cache.WasRecentlySuggested(Track("A")).Should().BeFalse();

        _cache.Count.Should().Be(0);
    }

    [Fact]
    public void ReadingALiveEntry_KeepsIt()
    {
        _cache.MarkAsSuggested([Track("A")], Hour);

        _cache.WasRecentlySuggested(Track("A")).Should().BeTrue();

        _cache.Count.Should().Be(1);
    }

    [Fact]
    public void MarkAsSuggested_EvictsExpiredEntries_AndKeepsLiveOnes()
    {
        _cache.MarkAsSuggested([Track("Short")], TimeSpan.FromMinutes(1));
        _cache.MarkAsSuggested([Track("Long")], Hour);
        _clock.UtcNow = Start.AddMinutes(1);

        _cache.MarkAsSuggested([Track("New")], Hour);

        _cache.Count.Should().Be(2);
        _cache.WasRecentlySuggested(Track("Short")).Should().BeFalse();
        _cache.WasRecentlySuggested(Track("Long")).Should().BeTrue();
        _cache.WasRecentlySuggested(Track("New")).Should().BeTrue();
    }

    [Fact]
    public void MarkAsSuggested_WithAZeroTimeToLive_StillEvictsPreviouslyExpiredEntries()
    {
        _cache.MarkAsSuggested([Track("A")], TimeSpan.Zero);
        _cache.Count.Should().Be(1);

        _cache.MarkAsSuggested([Track("B")], TimeSpan.Zero);

        _cache.Count.Should().Be(1, "A expired at the instant it was marked and is evicted by the next write");
    }

    [Fact]
    public void ReMarkingATrack_RefreshesItsExpiry()
    {
        _cache.MarkAsSuggested([Track("A")], TimeSpan.FromMinutes(10));
        _clock.UtcNow = Start.AddMinutes(9);

        _cache.MarkAsSuggested([Track("a")], TimeSpan.FromMinutes(10));
        _clock.UtcNow = Start.AddMinutes(18);

        _cache.WasRecentlySuggested(Track("A")).Should().BeTrue();
    }

    [Fact]
    public void ReMarkingWithAShorterTimeToLive_ShortensTheExpiry()
    {
        _cache.MarkAsSuggested([Track("A")], Hour);

        _cache.MarkAsSuggested([Track("A")], TimeSpan.Zero);

        _cache.WasRecentlySuggested(Track("A")).Should().BeFalse();
    }

    [Fact]
    public void ConcurrentReadsAndWrites_AreThreadSafe()
    {
        var tracks = Enumerable.Range(0, 50).Select(i => Track($"Song {i}")).ToArray();

        var act = () => Parallel.For(0, 2_000, i =>
        {
            var track = tracks[i % tracks.Length];
            if (i % 3 == 0)
            {
                _cache.MarkAsSuggested([track, tracks[(i + 7) % tracks.Length]], i % 2 == 0 ? Hour : TimeSpan.Zero);
            }
            else
            {
                _ = _cache.WasRecentlySuggested(track);
            }
        });

        act.Should().NotThrow();

        _cache.MarkAsSuggested(tracks, Hour);
        tracks.Should().OnlyContain(t => _cache.WasRecentlySuggested(t));
        _cache.Count.Should().Be(tracks.Length);
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;

        public DateOnly UtcToday => DateOnly.FromDateTime(UtcNow.UtcDateTime);
    }
}
