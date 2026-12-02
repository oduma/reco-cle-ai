// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #48, Epic #3 FR-2.2):
//   GetReplySuggestionsQuery(int ReplyId) : IQuery<TrackEnrichmentResult?>
//   GetReplySuggestionsQueryHandler(ISessionHistoryRepository, TrackEnricher)
//     - GetSuggestionsAsync(replyId) null -> null (no enrichment)
//     - otherwise TrackEnricher.EnrichAsync(tracks): library + album art; a failing library
//       degrades to discovery tracks with LibraryUnavailable = true.
// TrackEnricher is a sealed concrete class, so it runs for real over substituted ports.
// -----------------------------------------------------------------------------
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.Recommendations;
using Reco.Application.Recommendations.Models;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Queries;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.LibraryIntegration;
using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.SessionHistory;

public class GetReplySuggestionsQueryHandlerTests
{
    private static readonly TrackIdentity BlueInGreen = TrackIdentity.Create("Blue in Green", "Miles Davis", "Kind of Blue");
    private static readonly TrackIdentity Naima = TrackIdentity.Create("Naima", "John Coltrane");

    private readonly ISessionHistoryRepository _repository = Substitute.For<ISessionHistoryRepository>();
    private readonly IClementineLibraryGateway _library = Substitute.For<IClementineLibraryGateway>();
    private readonly IAlbumArtGateway _albumArt = Substitute.For<IAlbumArtGateway>();
    private readonly IAppSettingsReader _settings = Substitute.For<IAppSettingsReader>();

    public GetReplySuggestionsQueryHandlerTests()
    {
        _settings.GetDoubleAsync(Arg.Any<SettingKey>(), Arg.Any<double>(), Arg.Any<CancellationToken>()).Returns(0.75);
        _library.LoadInventoryAsync(Arg.Any<CancellationToken>()).Returns(
            [LocalTrackRecord.Create(BlueInGreen, "/music/blue-in-green.flac", 337)]);
        _albumArt.GetAlbumArtUrlsAsync(Arg.Any<IReadOnlyList<TrackIdentity>>(), Arg.Any<CancellationToken>())
            .Returns(ci => (IReadOnlyList<string?>)[.. ci.Arg<IReadOnlyList<TrackIdentity>>()
                .Select(t => t == BlueInGreen ? "https://art/kind-of-blue.jpg" : null)]);
    }

    private GetReplySuggestionsQueryHandler CreateHandler() =>
        new(_repository, new TrackEnricher(_library, _albumArt, _settings));

    [Fact]
    public async Task Handle_NoSuggestionsForReply_ReturnsNullWithoutEnriching()
    {
        _repository.GetSuggestionsAsync(9, Arg.Any<CancellationToken>()).Returns((IReadOnlyList<TrackIdentity>?)null);

        var result = await CreateHandler().Handle(new GetReplySuggestionsQuery(9), CancellationToken.None);

        result.Should().BeNull();
        await _library.DidNotReceiveWithAnyArgs().LoadInventoryAsync(default);
        await _albumArt.DidNotReceiveWithAnyArgs().GetAlbumArtUrlsAsync(default!, default);
    }

    [Fact]
    public async Task Handle_SuggestionsFound_ReturnsEnrichedTracksInOrder()
    {
        using var cts = new CancellationTokenSource();
        _repository.GetSuggestionsAsync(4, cts.Token).Returns([BlueInGreen, Naima]);

        var result = await CreateHandler().Handle(new GetReplySuggestionsQuery(4), cts.Token);

        result.Should().NotBeNull();
        result!.LibraryUnavailable.Should().BeFalse();
        result.Tracks.Should().Equal(
            new EnrichedTrack("Blue in Green", "Miles Davis", "Kind of Blue", InLocalLibrary: true,
                FilePath: "/music/blue-in-green.flac", DurationSeconds: 337, AlbumArtUrl: "https://art/kind-of-blue.jpg"),
            new EnrichedTrack("Naima", "John Coltrane", null, InLocalLibrary: false,
                FilePath: null, DurationSeconds: null, AlbumArtUrl: null));
        await _library.Received(1).LoadInventoryAsync(cts.Token);
    }

    [Fact]
    public async Task Handle_LibraryUnavailable_ReturnsDiscoveryTracksFlaggedUnavailable()
    {
        _repository.GetSuggestionsAsync(4, Arg.Any<CancellationToken>()).Returns([BlueInGreen]);
        _library.LoadInventoryAsync(Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<LocalTrackRecord>>(_ => throw new IOException("database is locked"));

        var result = await CreateHandler().Handle(new GetReplySuggestionsQuery(4), CancellationToken.None);

        result!.LibraryUnavailable.Should().BeTrue();
        result.Tracks.Should().ContainSingle().Which.Should().Be(
            new EnrichedTrack("Blue in Green", "Miles Davis", "Kind of Blue", InLocalLibrary: false,
                FilePath: null, DurationSeconds: null, AlbumArtUrl: "https://art/kind-of-blue.jpg"));
    }

    [Fact]
    public async Task Handle_EmptySuggestionList_ReturnsEmptyResult()
    {
        _repository.GetSuggestionsAsync(4, Arg.Any<CancellationToken>()).Returns([]);

        var result = await CreateHandler().Handle(new GetReplySuggestionsQuery(4), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Tracks.Should().BeEmpty();
        result.LibraryUnavailable.Should().BeFalse();
    }
}
