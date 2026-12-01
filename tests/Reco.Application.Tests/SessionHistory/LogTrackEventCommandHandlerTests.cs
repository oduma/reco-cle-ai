// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #48, Epic #3 FR-2.2):
//   LogTrackEventCommand(string? EventType, string? Title, string? Artist, string? Album,
//                        double? DurationSeconds, DateTimeOffset? Timestamp) : ICommand<LogTrackEventResult>
//   LogTrackEventCommandHandler(ISessionHistoryRepository, IAppSettingsRepository, IDateTimeProvider)
//     - unknown / blank / non-client-loggable event type -> InvalidEventType (no I/O, never throws)
//     - blank title or artist, negative or NaN duration      -> InvalidTrack (no I/O, never throws)
//     - otherwise SessionEvent.CreateTrackInteraction(0, type, Timestamp ?? clock.UtcNow,
//       active prompt set name (blank -> "Default"), track, duration) -> AddEventAsync -> Logged
// -----------------------------------------------------------------------------
using Reco.Application.Common.Abstractions;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Commands;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.SessionHistory;
using static Reco.Application.Tests.SessionHistory.SessionHistoryTestData;

namespace Reco.Application.Tests.SessionHistory;

public class LogTrackEventCommandHandlerTests
{
    private readonly ISessionHistoryRepository _repository = Substitute.For<ISessionHistoryRepository>();
    private readonly IAppSettingsRepository _settings = Substitute.For<IAppSettingsRepository>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly List<SessionEvent> _added = [];

    public LogTrackEventCommandHandlerTests()
    {
        _clock.UtcNow.Returns(Now);
        _settings.GivenActiveName("Jazz");
        _repository.AddEventAsync(Arg.Do<SessionEvent>(_added.Add), Arg.Any<CancellationToken>()).Returns(42);
    }

    private LogTrackEventCommandHandler CreateHandler() => new(_repository, _settings, _clock);

    private static LogTrackEventCommand Command(
        string? eventType = "track-added",
        string? title = "Blue in Green",
        string? artist = "Miles Davis",
        string? album = "Kind of Blue",
        double? duration = 337.5,
        DateTimeOffset? timestamp = null) =>
        new(eventType, title, artist, album, duration, timestamp);

    // ── Event type validation ────────────────────────────────────────────────

    [Theory]
    [InlineData("track-added")]
    [InlineData("track-youtube")]
    [InlineData("TRACK-YouTube")]
    public async Task Handle_ClientLoggableEventType_LogsCanonicalType(string eventType)
    {
        var result = await CreateHandler().Handle(Command(eventType: eventType), CancellationToken.None);

        result.Should().Be(LogTrackEventResult.Logged);
        _added.Should().ContainSingle()
            .Which.EventType.Should().Be(SessionEventType.From(eventType));
    }

    [Theory]
    [InlineData("user-chat")]
    [InlineData("ai-reply")]
    [InlineData("track-suggestions")]
    public async Task Handle_NonClientLoggableEventType_ReturnsInvalidEventTypeWithoutIo(string eventType)
    {
        var result = await CreateHandler().Handle(Command(eventType: eventType), CancellationToken.None);

        result.Should().Be(LogTrackEventResult.InvalidEventType);
        await AssertNoIoAsync();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("track-played")]
    public async Task Handle_UnknownOrBlankEventType_ReturnsInvalidEventTypeWithoutIo(string? eventType)
    {
        var result = await CreateHandler().Handle(Command(eventType: eventType), CancellationToken.None);

        result.Should().Be(LogTrackEventResult.InvalidEventType);
        await AssertNoIoAsync();
    }

    // ── Track validation ─────────────────────────────────────────────────────

    [Theory]
    [InlineData(null, "Miles Davis")]
    [InlineData("  ", "Miles Davis")]
    [InlineData("Blue in Green", null)]
    [InlineData("Blue in Green", "")]
    public async Task Handle_BlankTitleOrArtist_ReturnsInvalidTrackWithoutIo(string? title, string? artist)
    {
        var result = await CreateHandler().Handle(Command(title: title, artist: artist), CancellationToken.None);

        result.Should().Be(LogTrackEventResult.InvalidTrack);
        await AssertNoIoAsync();
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(double.NaN)]
    public async Task Handle_NegativeOrNaNDuration_ReturnsInvalidTrackWithoutIo(double duration)
    {
        var result = await CreateHandler().Handle(Command(duration: duration), CancellationToken.None);

        result.Should().Be(LogTrackEventResult.InvalidTrack);
        await AssertNoIoAsync();
    }

    // ── Persistence ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Handle_ValidEvent_AddsTrackInteractionForActivePromptSet()
    {
        using var cts = new CancellationTokenSource();

        await CreateHandler().Handle(
            Command(title: " Blue in Green ", artist: "Miles Davis", album: "Kind of Blue", duration: 337.5), cts.Token);

        await _repository.Received(1).AddEventAsync(Arg.Any<SessionEvent>(), cts.Token);
        var added = _added.Should().ContainSingle().Subject;
        added.Id.Should().Be(0);
        added.PromptSetName.Should().Be("Jazz");
        added.Track!.Title.Should().Be("Blue in Green");
        added.Track.Artist.Should().Be("Miles Davis");
        added.Track.Album.Should().Be("Kind of Blue");
        added.DurationSeconds.Should().Be(337.5);
        added.UserLabel.Should().Be(SessionEvent.DefaultUserLabel);
        added.Content.Should().BeNull();
    }

    [Fact]
    public async Task Handle_NullDurationAndAlbum_AreStoredAsNull()
    {
        await CreateHandler().Handle(Command(album: null, duration: null), CancellationToken.None);

        var added = _added.Should().ContainSingle().Subject;
        added.DurationSeconds.Should().BeNull();
        added.Track!.Album.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ZeroDuration_IsLogged()
    {
        var result = await CreateHandler().Handle(Command(duration: 0), CancellationToken.None);

        result.Should().Be(LogTrackEventResult.Logged);
        _added.Should().ContainSingle().Which.DurationSeconds.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ExplicitTimestamp_IsUsedInsteadOfClock()
    {
        var explicitTimestamp = new DateTimeOffset(2026, 11, 30, 21, 15, 0, TimeSpan.FromHours(2));

        await CreateHandler().Handle(Command(timestamp: explicitTimestamp), CancellationToken.None);

        _added.Should().ContainSingle().Which.Timestamp.Should().Be(explicitTimestamp);
    }

    [Fact]
    public async Task Handle_NoTimestamp_UsesClockUtcNow()
    {
        await CreateHandler().Handle(Command(timestamp: null), CancellationToken.None);

        _added.Should().ContainSingle().Which.Timestamp.Should().Be(Now);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Handle_ActivePromptSetAbsentOrBlank_LogsUnderDefault(string? active)
    {
        _settings.GivenActiveName(active);

        await CreateHandler().Handle(Command(), CancellationToken.None);

        _added.Should().ContainSingle().Which.PromptSetName.Should().Be("Default");
    }

    private async Task AssertNoIoAsync()
    {
        await _repository.DidNotReceiveWithAnyArgs().AddEventAsync(default!, default);
        await _settings.DidNotReceiveWithAnyArgs().GetAsync(default!, default);
    }
}
