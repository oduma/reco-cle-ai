// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #87, Epic #83 FR-4.1 / AC-7) - AlbumArtCache.
//
//   * Singleton, ConcurrentDictionary keyed case-insensitively by "{Artist}|{Title}"
//   * the album is NOT part of the key
//   * stores hits and null ("looked up, no art") results; Set overwrites
// ─────────────────────────────────────────────────────────────────────────────

using Reco.Domain.Recommendations;
using Reco.Infrastructure.LibraryIntegration;

namespace Reco.Infrastructure.Tests.LibraryIntegration;

public sealed class AlbumArtCacheTests
{
    private readonly AlbumArtCache _cache = new();

    [Fact]
    public void TryGet_UnknownTrack_ReturnsFalse()
    {
        _cache.TryGet(TrackIdentity.Create("So What", "Miles Davis"), out var url).Should().BeFalse();
        url.Should().BeNull();
    }

    [Fact]
    public void Set_StoresHit_KeyedCaseInsensitively_IgnoringAlbum()
    {
        _cache.Set(TrackIdentity.Create("So What", "Miles Davis", "Kind of Blue"), "https://img/big.jpg");

        _cache.TryGet(TrackIdentity.Create("SO WHAT", "miles davis", "Another Album"), out var url).Should().BeTrue();
        url.Should().Be("https://img/big.jpg");
    }

    [Fact]
    public void Set_StoresNullMiss()
    {
        _cache.Set(TrackIdentity.Create("So What", "Miles Davis"), null);

        _cache.TryGet(TrackIdentity.Create("So What", "Miles Davis"), out var url).Should().BeTrue();
        url.Should().BeNull();
    }

    [Fact]
    public void Set_OverwritesExistingEntry()
    {
        _cache.Set(TrackIdentity.Create("So What", "Miles Davis"), "https://img/one.jpg");
        _cache.Set(TrackIdentity.Create("so what", "MILES DAVIS"), "https://img/two.jpg");

        _cache.TryGet(TrackIdentity.Create("So What", "Miles Davis"), out var url).Should().BeTrue();
        url.Should().Be("https://img/two.jpg");
    }

    [Fact]
    public void DifferentTitles_AreDistinctEntries()
    {
        _cache.Set(TrackIdentity.Create("So What", "Miles Davis"), "https://img/one.jpg");

        _cache.TryGet(TrackIdentity.Create("Blue in Green", "Miles Davis"), out _).Should().BeFalse();
    }
}
