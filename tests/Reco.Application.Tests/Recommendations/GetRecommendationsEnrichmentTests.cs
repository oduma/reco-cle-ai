// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #49, Epic #3 FR-1.8):
//   No tracks after filtering -> no Clementine / album-art calls, Message "No specific tracks were identified
//   for this request.". Otherwise TrackEnricher.MatchAsync, then LOCAL tracks are filtered through
//   ISuggestionCache (TTL = RECOMMENDATION_SUGGESTION_CACHE_MINUTES from IAppSettingsReader, default 60,
//   clamped >= 0); when every local track is cached they are all returned; discovery tracks are always
//   returned; original order is preserved; MarkAsSuggested(localToReturn, TTL); then one batch album-art lookup.
//   Library unavailable -> TrackEnrichmentResult.LibraryUnavailableMessage.
// Ported from legacy AlbumArtEnrichmentTests.
// -----------------------------------------------------------------------------
using Reco.Application.Recommendations.Models;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;
using static Reco.Application.Tests.Recommendations.RecommendationsHarness;

namespace Reco.Application.Tests.Recommendations;

public class GetRecommendationsEnrichmentTests
{
    private readonly RecommendationsHarness _h = new();

    private List<TrackIdentity> MarkedTracks(TimeSpan ttl) =>
        [.. (IEnumerable<TrackIdentity>)_h.Cache.ReceivedCalls()
            .Single(c => c.GetMethodInfo().Name == nameof(_h.Cache.MarkAsSuggested) && (TimeSpan)c.GetArguments()[1]! == ttl)
            .GetArguments()[0]!];

    // ── No tracks ─────────────────────────────────────────────────────────

    [Fact]
    public async Task NoTracks_SkipsLibraryAndAlbumArt()
    {
        _h.GivenGemini(Narrative);

        var result = await _h.SendAsync();

        result.Tracks.Should().BeEmpty();
        result.Message.Should().Be("No specific tracks were identified for this request.");
        result.Mode.Should().Be(ChatMode.Recommend);
        await _h.Library.DidNotReceiveWithAnyArgs().LoadInventoryAsync(default);
        await _h.AlbumArt.DidNotReceiveWithAnyArgs().GetAlbumArtUrlsAsync(default!, default);
        _h.Cache.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task AllTracksAvoided_IsTreatedAsNoTracks()
    {
        _h.GivenString(AppSettingKeys.AvoidedArtists, "Miles Davis");

        var result = await _h.SendAsync();

        result.Tracks.Should().BeEmpty();
        result.Message.Should().Be("No specific tracks were identified for this request.");
        await _h.Library.DidNotReceiveWithAnyArgs().LoadInventoryAsync(default);
    }

    // ── Library matching and album art ────────────────────────────────────

    [Fact]
    public async Task EachTrack_ReceivesLibraryStatusAndAlbumArt()
    {
        _h.GivenLibrary(Local("So What", "Miles Davis", "/music/so-what.flac", 545));
        _h.GivenGemini(Narrative, Track("So What", "Miles Davis", "Kind of Blue"), Track("Naima", "John Coltrane"));

        var result = await _h.SendAsync();

        result.Message.Should().BeNull();
        result.Tracks.Should().Equal(
            new EnrichedTrack("So What", "Miles Davis", "Kind of Blue", true, "/music/so-what.flac", 545, "art:So What"),
            new EnrichedTrack("Naima", "John Coltrane", null, false, null, null, "art:Naima"));
        await _h.AlbumArt.Received(1).GetAlbumArtUrlsAsync(Arg.Any<IReadOnlyList<TrackIdentity>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AlbumArtReturningNull_DoesNotBreakResponse()
    {
        _h.AlbumArt.GetAlbumArtUrlsAsync(Arg.Any<IReadOnlyList<TrackIdentity>>(), Arg.Any<CancellationToken>())
            .Returns(ci => (IReadOnlyList<string?>)[.. ci.Arg<IReadOnlyList<TrackIdentity>>().Select(_ => (string?)null)]);

        var result = await _h.SendAsync();

        result.Tracks.Should().ContainSingle().Which.AlbumArtUrl.Should().BeNull();
    }

    [Fact]
    public async Task LibraryUnavailable_ShowsAllAsDiscoveryWithMessage()
    {
        _h.Library.LoadInventoryAsync(Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<Domain.LibraryIntegration.LocalTrackRecord>>(_ => throw new FileNotFoundException("gone"));
        _h.GivenGemini(Narrative, Track("So What", "Miles Davis"), Track("Naima", "John Coltrane"));

        var result = await _h.SendAsync();

        result.Message.Should().Be(TrackEnrichmentResult.LibraryUnavailableMessage);
        result.Tracks.Should().HaveCount(2).And.OnlyContain(t => !t.InLocalLibrary && t.AlbumArtUrl != null);
        MarkedTracks(TimeSpan.FromMinutes(60)).Should().BeEmpty();
    }

    // ── Suggestion cache ──────────────────────────────────────────────────

    [Fact]
    public async Task CachedLocalTracks_AreDropped_DiscoveryKept_OrderPreserved()
    {
        _h.GivenLibrary(Local("A1", "Artist"), Local("A2", "Artist"));
        _h.GivenGemini(Narrative, Track("A1", "Artist"), Track("D1", "Other"), Track("A2", "Artist"), Track("D2", "Other"));
        _h.GivenCached("A1", "D1");

        var result = await _h.SendAsync();

        result.Tracks.Select(t => t.Title).Should().Equal("D1", "A2", "D2");
        MarkedTracks(TimeSpan.FromMinutes(60)).Select(t => t.Title).Should().Equal("A2");
        _h.Cache.DidNotReceive().WasRecentlySuggested(Arg.Is<TrackIdentity>(t => t.Title.StartsWith('D')));
    }

    [Fact]
    public async Task AllLocalTracksCached_OverridesCacheAndReturnsThemAll()
    {
        _h.GivenLibrary(Local("A1", "Artist"), Local("A2", "Artist"));
        _h.GivenGemini(Narrative, Track("A1", "Artist"), Track("D1", "Other"), Track("A2", "Artist"));
        _h.GivenCached("A1", "A2");

        var result = await _h.SendAsync();

        result.Tracks.Select(t => t.Title).Should().Equal("A1", "D1", "A2");
        MarkedTracks(TimeSpan.FromMinutes(60)).Select(t => t.Title).Should().Equal("A1", "A2");
    }

    [Fact]
    public async Task OnlyDiscoveryTracks_MarksNothing()
    {
        var result = await _h.SendAsync();

        result.Tracks.Should().ContainSingle().Which.InLocalLibrary.Should().BeFalse();
        MarkedTracks(TimeSpan.FromMinutes(60)).Should().BeEmpty();
    }

    [Theory]
    [InlineData(15, 15)]
    [InlineData(0, 0)]
    [InlineData(-10, 0)]
    public async Task CacheTtl_ComesFromSettingsAndIsClampedAtZero(int configured, int expectedMinutes)
    {
        _h.GivenInt(AppSettingKeys.RecommendationSuggestionCacheMinutes, configured);
        _h.GivenLibrary(Local("So What", "Miles Davis"));

        await _h.SendAsync();

        MarkedTracks(TimeSpan.FromMinutes(expectedMinutes)).Select(t => t.Title).Should().Equal("So What");
        await _h.Settings.Received(1).GetIntAsync(
            SettingKey.Create(AppSettingKeys.RecommendationSuggestionCacheMinutes), 60, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CallerCancellationDuringEnrichment_Propagates()
    {
        _h.Library.LoadInventoryAsync(Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<Domain.LibraryIntegration.LocalTrackRecord>>(_ => throw new OperationCanceledException());

        var act = () => _h.SendAsync();

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
