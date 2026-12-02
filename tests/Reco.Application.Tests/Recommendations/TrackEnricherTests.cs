// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #47, Epic #3):
//   sealed record EnrichedTrack(string Title, string Artist, string? Album, bool InLocalLibrary,
//       string? FilePath, double? DurationSeconds, string? AlbumArtUrl)
//   sealed record TrackEnrichmentResult(IReadOnlyList<EnrichedTrack> Tracks, bool LibraryUnavailable)
//       const LibraryUnavailableMessage
//   sealed class TrackEnricher(IClementineLibraryGateway, IAlbumArtGateway, IAppSettingsReader)   (Epic #83 FR-3.2)
//     MatchAsync        - library match via TrackMatchingPolicy.IsMatch at CLEMENTINE_MATCH_THRESHOLD
//                         (default 0.75; outside [0, 1] or NaN -> 0.75). Any non-cancellation failure ->
//                         all discovery + LibraryUnavailable. Cancellation propagates.
//     AddAlbumArtAsync  - empty -> [] without calling the gateway; otherwise ONE batch call to
//                         IAlbumArtGateway.GetAlbumArtUrlsAsync with the identities in order, URLs mapped
//                         back in order (nulls preserved). Caller cancellation propagates.
//     EnrichAsync       - MatchAsync then AddAlbumArtAsync.
// -----------------------------------------------------------------------------
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.Recommendations;
using Reco.Application.Recommendations.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.LibraryIntegration;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.Recommendations;

public class TrackEnricherTests
{
    private static readonly SettingKey ThresholdKey = SettingKey.Create(AppSettingKeys.ClementineMatchThreshold);

    private readonly IClementineLibraryGateway _library = Substitute.For<IClementineLibraryGateway>();
    private readonly IAlbumArtGateway _albumArt = Substitute.For<IAlbumArtGateway>();
    private readonly IAppSettingsReader _settings = Substitute.For<IAppSettingsReader>();

    public TrackEnricherTests()
    {
        GivenThreshold(0.75);
        GivenLibrary();
    }

    // ── Empty input ───────────────────────────────────────────────────────

    [Fact]
    public async Task EnrichAsync_EmptyInput_ReturnsEmptyWithoutCallingProviders()
    {
        var result = await CreateEnricher().EnrichAsync([]);

        result.Tracks.Should().BeEmpty();
        result.LibraryUnavailable.Should().BeFalse();
        await _library.DidNotReceiveWithAnyArgs().LoadInventoryAsync(default);
        await _albumArt.DidNotReceiveWithAnyArgs().GetAlbumArtUrlsAsync(default!, default);
    }

    [Fact]
    public async Task AddAlbumArtAsync_EmptyInput_ReturnsEmpty()
    {
        var result = await CreateEnricher().AddAlbumArtAsync([]);

        result.Should().BeEmpty();
        await _albumArt.DidNotReceiveWithAnyArgs().GetAlbumArtUrlsAsync(default!, default);
    }

    // ── Matching ──────────────────────────────────────────────────────────

    [Fact]
    public async Task MatchAsync_LibraryMatch_FillsLocalFields()
    {
        GivenLibrary(Local("So What", "Miles Davis", @"C:\music\so-what.flac", 545));

        var result = await CreateEnricher().MatchAsync([Track("So What", "Miles Davis", "Kind of Blue")]);

        result.LibraryUnavailable.Should().BeFalse();
        result.Tracks.Should().ContainSingle().Which.Should().Be(
            new EnrichedTrack("So What", "Miles Davis", "Kind of Blue", true, @"C:\music\so-what.flac", 545, null));
    }

    [Fact]
    public async Task MatchAsync_NoLibraryMatch_IsDiscovery()
    {
        GivenLibrary(Local("Naima", "John Coltrane", "/music/naima.mp3", 260));

        var result = await CreateEnricher().MatchAsync([Track("So What", "Miles Davis")]);

        result.LibraryUnavailable.Should().BeFalse();
        result.Tracks.Should().ContainSingle().Which.Should().Be(
            new EnrichedTrack("So What", "Miles Davis", null, false, null, null, null));
    }

    [Fact]
    public async Task MatchAsync_MatchIsFuzzyOnNormalizedArtistAndTitle()
    {
        GivenLibrary(Local("so what!", "MILES DAVIS", "/music/so-what.flac", null));

        var result = await CreateEnricher().MatchAsync([Track("So What", "Miles Davis")]);

        result.Tracks[0].InLocalLibrary.Should().BeTrue();
        result.Tracks[0].FilePath.Should().Be("/music/so-what.flac");
        result.Tracks[0].DurationSeconds.Should().BeNull();
    }

    [Fact]
    public async Task MatchAsync_UsesFirstMatchingLibraryTrack()
    {
        GivenLibrary(
            Local("Other", "Someone", "/music/other.mp3", 10),
            Local("So What", "Miles Davis", "/music/first.flac", 1),
            Local("So What", "Miles Davis", "/music/second.flac", 2));

        var result = await CreateEnricher().MatchAsync([Track("So What", "Miles Davis")]);

        result.Tracks[0].FilePath.Should().Be("/music/first.flac");
        result.Tracks[0].DurationSeconds.Should().Be(1);
    }

    [Fact]
    public async Task MatchAsync_PreservesInputOrderForMixedTracks()
    {
        GivenLibrary(Local("Naima", "John Coltrane", "/music/naima.mp3", 260));

        var result = await CreateEnricher().MatchAsync(
        [
            Track("So What", "Miles Davis"),
            Track("Naima", "John Coltrane"),
        ]);

        result.Tracks.Select(t => (t.Title, t.InLocalLibrary)).Should().Equal(
            ("So What", false),
            ("Naima", true));
    }

    [Fact]
    public async Task MatchAsync_ForwardsCancellationTokenAndReadsThresholdSetting()
    {
        using var cts = new CancellationTokenSource();

        await CreateEnricher().MatchAsync([Track("So What", "Miles Davis")], cts.Token);

        await _library.Received(1).LoadInventoryAsync(cts.Token);
        await _settings.Received(1).GetDoubleAsync(ThresholdKey, 0.75, cts.Token);
    }

    // ── Threshold ─────────────────────────────────────────────────────────

    [Theory]
    [InlineData(0.9, true)]   // artist substring scores exactly 0.9 -> meets threshold
    [InlineData(0.91, false)] // just above the score -> no match
    [InlineData(0.0, true)]   // lower bound is valid
    public async Task MatchAsync_AppliesConfiguredThresholdInclusively(double threshold, bool expectedMatch)
    {
        GivenThreshold(threshold);
        GivenLibrary(Local("So What", "Miles Davis Quintet", "/music/so-what.flac", 545));

        var result = await CreateEnricher().MatchAsync([Track("So What", "Miles Davis")]);

        result.Tracks[0].InLocalLibrary.Should().Be(expectedMatch);
    }

    [Fact]
    public async Task MatchAsync_UpperBoundThresholdRequiresExactNormalizedMatch()
    {
        GivenThreshold(1.0);
        GivenLibrary(
            Local("So What", "Miles Davis Quintet", "/music/quintet.flac", 1),
            Local("So What", "Miles Davis", "/music/exact.flac", 2));

        var result = await CreateEnricher().MatchAsync([Track("So What", "Miles Davis")]);

        result.Tracks[0].FilePath.Should().Be("/music/exact.flac");
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public async Task MatchAsync_InvalidHighOrNaNThreshold_FallsBackTo075(double configured)
    {
        // A 0.9 artist score matches at 0.75 but would fail at the configured value.
        GivenThreshold(configured);
        GivenLibrary(Local("So What", "Miles Davis Quintet", "/music/so-what.flac", 545));

        var result = await CreateEnricher().MatchAsync([Track("So What", "Miles Davis")]);

        result.Tracks[0].InLocalLibrary.Should().BeTrue();
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(double.NegativeInfinity)]
    public async Task MatchAsync_NegativeThreshold_FallsBackTo075(double configured)
    {
        // Jaccard("red blue", "red green") = 1/3: matches at a negative threshold, not at 0.75.
        GivenThreshold(configured);
        GivenLibrary(Local("Red Green", "Miles Davis", "/music/red-green.flac", 100));

        var result = await CreateEnricher().MatchAsync([Track("Red Blue", "Miles Davis")]);

        result.Tracks[0].InLocalLibrary.Should().BeFalse();
    }

    // ── Degraded library ──────────────────────────────────────────────────

    [Fact]
    public async Task MatchAsync_LibraryThrows_AllDiscoveryAndLibraryUnavailable()
    {
        _library.LoadInventoryAsync(Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<LocalTrackRecord>>(_ => throw new InvalidOperationException("db locked"));

        var result = await CreateEnricher().MatchAsync(
        [
            Track("So What", "Miles Davis", "Kind of Blue"),
            Track("Naima", "John Coltrane"),
        ]);

        result.LibraryUnavailable.Should().BeTrue();
        result.Tracks.Should().Equal(
            new EnrichedTrack("So What", "Miles Davis", "Kind of Blue", false, null, null, null),
            new EnrichedTrack("Naima", "John Coltrane", null, false, null, null, null));
    }

    [Fact]
    public async Task MatchAsync_LibraryFaultedTask_IsDegraded()
    {
        _library.LoadInventoryAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<IReadOnlyList<LocalTrackRecord>>(new IOException("missing file")));

        var result = await CreateEnricher().MatchAsync([Track("So What", "Miles Davis")]);

        result.LibraryUnavailable.Should().BeTrue();
        result.Tracks[0].InLocalLibrary.Should().BeFalse();
    }

    [Fact]
    public async Task MatchAsync_ThresholdSettingThrows_IsDegraded()
    {
        GivenLibrary(Local("So What", "Miles Davis", "/music/so-what.flac", 545));
        _settings.GetDoubleAsync(ThresholdKey, Arg.Any<double>(), Arg.Any<CancellationToken>())
            .Returns<double>(_ => throw new InvalidOperationException("settings unavailable"));

        var result = await CreateEnricher().MatchAsync([Track("So What", "Miles Davis")]);

        result.LibraryUnavailable.Should().BeTrue();
        result.Tracks[0].InLocalLibrary.Should().BeFalse();
    }

    [Fact]
    public async Task MatchAsync_Cancellation_Propagates()
    {
        _library.LoadInventoryAsync(Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<LocalTrackRecord>>(_ => throw new OperationCanceledException());

        var act = () => CreateEnricher().MatchAsync([Track("So What", "Miles Davis")]);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task MatchAsync_TaskCanceled_Propagates()
    {
        _library.LoadInventoryAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromCanceled<IReadOnlyList<LocalTrackRecord>>(new CancellationToken(canceled: true)));

        var act = () => CreateEnricher().EnrichAsync([Track("So What", "Miles Davis")]);

        await act.Should().ThrowAsync<OperationCanceledException>();
        await _albumArt.DidNotReceiveWithAnyArgs().GetAlbumArtUrlsAsync(default!, default);
    }

    [Fact]
    public void LibraryUnavailableMessage_MatchesLegacyText()
    {
        TrackEnrichmentResult.LibraryUnavailableMessage.Should().Be(
            "Your local library is currently unavailable. Showing all tracks as discovery suggestions.");
    }

    // ── Album art ─────────────────────────────────────────────────────────

    [Fact]
    public async Task AddAlbumArtAsync_CallsGatewayOnceWithIdentitiesInOrder_AndMapsUrlsInOrder()
    {
        GivenArt("https://art/so-what.jpg", null, "https://art/blue.jpg");
        var so = new EnrichedTrack("So What", "Miles Davis", "Kind of Blue", true, "/m/so.flac", 545, null);
        var naima = new EnrichedTrack("Naima", "John Coltrane", null, false, null, null, null);
        var blue = new EnrichedTrack("Blue in Green", "Miles Davis", "Kind of Blue", false, null, null, null);

        var result = await CreateEnricher().AddAlbumArtAsync([so, naima, blue]);

        result.Should().Equal(
            so with { AlbumArtUrl = "https://art/so-what.jpg" },
            naima with { AlbumArtUrl = null },
            blue with { AlbumArtUrl = "https://art/blue.jpg" });
        SingleBatchRequested().Should().Equal(
            Track("So What", "Miles Davis", "Kind of Blue"),
            Track("Naima", "John Coltrane"),
            Track("Blue in Green", "Miles Davis", "Kind of Blue"));
    }

    [Fact]
    public async Task AddAlbumArtAsync_AllNullUrls_ArePreserved()
    {
        GivenArt(null, null);
        var one = new EnrichedTrack("One", "Artist", null, false, null, null, "stale");
        var two = new EnrichedTrack("Two", "Artist", null, false, null, null, null);

        var result = await CreateEnricher().AddAlbumArtAsync([one, two]);

        result.Select(t => t.AlbumArtUrl).Should().Equal(null, null);
    }

    [Fact]
    public async Task AddAlbumArtAsync_ForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        GivenArt("https://art/one.jpg");

        await CreateEnricher().AddAlbumArtAsync([new EnrichedTrack("One", "Artist", null, false, null, null, null)], cts.Token);

        await _albumArt.Received(1).GetAlbumArtUrlsAsync(Arg.Any<IReadOnlyList<TrackIdentity>>(), cts.Token);
    }

    [Fact]
    public async Task AddAlbumArtAsync_Cancellation_Propagates()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _albumArt.GetAlbumArtUrlsAsync(Arg.Any<IReadOnlyList<TrackIdentity>>(), cts.Token)
            .Returns<IReadOnlyList<string?>>(_ => throw new OperationCanceledException(cts.Token));

        var act = () => CreateEnricher().AddAlbumArtAsync(
            [new EnrichedTrack("One", "Artist", null, false, null, null, null)], cts.Token);

        (await act.Should().ThrowAsync<OperationCanceledException>()).Which.CancellationToken.Should().Be(cts.Token);
    }

    // ── End to end ────────────────────────────────────────────────────────

    [Fact]
    public async Task EnrichAsync_MatchesThenAddsAlbumArt()
    {
        GivenLibrary(Local("So What", "Miles Davis", "/music/so-what.flac", 545));
        GivenArt("https://art/so-what.jpg", null);

        var result = await CreateEnricher().EnrichAsync(
        [
            Track("So What", "Miles Davis", "Kind of Blue"),
            Track("Naima", "John Coltrane"),
        ]);

        result.LibraryUnavailable.Should().BeFalse();
        result.Tracks.Should().Equal(
            new EnrichedTrack("So What", "Miles Davis", "Kind of Blue", true, "/music/so-what.flac", 545, "https://art/so-what.jpg"),
            new EnrichedTrack("Naima", "John Coltrane", null, false, null, null, null));
    }

    [Fact]
    public async Task EnrichAsync_LibraryUnavailable_StillAddsAlbumArtAndKeepsFlag()
    {
        _library.LoadInventoryAsync(Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<LocalTrackRecord>>(_ => throw new InvalidOperationException("db locked"));
        GivenArt("https://art/so-what.jpg");

        var result = await CreateEnricher().EnrichAsync([Track("So What", "Miles Davis")]);

        result.LibraryUnavailable.Should().BeTrue();
        result.Tracks.Should().ContainSingle().Which.Should().Be(
            new EnrichedTrack("So What", "Miles Davis", null, false, null, null, "https://art/so-what.jpg"));
    }

    // ── EnrichedTrack ─────────────────────────────────────────────────────

    [Fact]
    public void EnrichedTrack_ToTrackIdentity_RoundTripsTitleArtistAndAlbum()
    {
        var track = new EnrichedTrack("So What", "Miles Davis", "Kind of Blue", true, "/m.flac", 1, "https://art");

        track.ToTrackIdentity().Should().Be(Track("So What", "Miles Davis", "Kind of Blue"));
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private TrackEnricher CreateEnricher() => new(_library, _albumArt, _settings);

    private void GivenArt(params string?[] urls) =>
        _albumArt.GetAlbumArtUrlsAsync(Arg.Any<IReadOnlyList<TrackIdentity>>(), Arg.Any<CancellationToken>())
            .Returns((IReadOnlyList<string?>)urls);

    private IReadOnlyList<TrackIdentity> SingleBatchRequested()
    {
        var call = _albumArt.ReceivedCalls().Should().ContainSingle().Subject;
        return (IReadOnlyList<TrackIdentity>)call.GetArguments()[0]!;
    }

    private void GivenThreshold(double threshold) =>
        _settings.GetDoubleAsync(ThresholdKey, 0.75, Arg.Any<CancellationToken>()).Returns(threshold);

    private void GivenLibrary(params LocalTrackRecord[] tracks) =>
        _library.LoadInventoryAsync(Arg.Any<CancellationToken>()).Returns(tracks);

    private static TrackIdentity Track(string title, string artist, string? album = null) =>
        TrackIdentity.Create(title, artist, album);

    private static LocalTrackRecord Local(string title, string artist, string? path, double? duration) =>
        LocalTrackRecord.Create(TrackIdentity.Create(title, artist), path, duration);
}
