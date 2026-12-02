// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #47, Epic #3 FR-2.1):
//   sealed record SessionContext(IReadOnlyList<ConversationMessage> History, string? Preamble)
//   sealed class SessionContextAssembler(ISessionHistoryRepository, IAppSettingsReader, IDateTimeProvider)
//     Task<SessionContext> AssembleAsync(string promptSetName, CancellationToken cancellationToken = default)
//     - no events -> ([], null); the default-duration setting is not read.
//     - history: UserChat -> "user", AiReply -> "model"; track events and suggestions excluded.
//     - preamble byte-identical to legacy Reco.Api/Services/SessionContextBuilder.cs, but the clock
//       comes from IDateTimeProvider.UtcNow.
//     - SESSION_DEFAULT_TRACK_DURATION_SECONDS (default 210); non-positive / non-finite -> 210.
// -----------------------------------------------------------------------------
using System.Globalization;
using Reco.Application.Common.Abstractions;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.SessionHistory;
using Reco.Application.SessionHistory.Abstractions;
using Reco.Application.SessionHistory.Models;
using Reco.Application.SettingsAndPrompts.Abstractions;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Application.Tests.SessionHistory;

public class SessionContextAssemblerTests
{
    private const string PromptSetName = "Context Set";
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 15, 0, TimeSpan.Zero);
    private static readonly SettingKey DurationKey = SettingKey.Create(AppSettingKeys.SessionDefaultTrackDurationSeconds);
    private static readonly string NewLine = Environment.NewLine;

    private readonly ISessionHistoryRepository _repository = Substitute.For<ISessionHistoryRepository>();
    private readonly IAppSettingsReader _settings = Substitute.For<IAppSettingsReader>();
    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private int _nextId = 1;

    public SessionContextAssemblerTests()
    {
        _clock.UtcNow.Returns(Now);
        GivenDefaultDuration(210.0);
    }

    // ── Empty log ─────────────────────────────────────────────────────────

    [Fact]
    public async Task EmptyLog_ReturnsEmptyHistoryAndNullPreamble()
    {
        var context = await AssembleAsync();

        context.History.Should().BeEmpty();
        context.Preamble.Should().BeNull();
        await _settings.DidNotReceiveWithAnyArgs().GetDoubleAsync(default!, default, default);
    }

    // ── Prompt set scoping ────────────────────────────────────────────────

    [Fact]
    public async Task PromptSetNameAndCancellationToken_AreForwardedToRepository()
    {
        using var cts = new CancellationTokenSource();
        GivenEvents(UserChat(Now.AddMinutes(-1), "jazz"));

        var context = await CreateAssembler().AssembleAsync(PromptSetName, cts.Token);

        await _repository.Received(1).GetActiveEventsAsync(PromptSetName, cts.Token);
        await _repository.DidNotReceive().GetActiveEventsAsync(
            Arg.Is<string>(n => n != PromptSetName), Arg.Any<CancellationToken>());
        await _settings.Received(1).GetDoubleAsync(DurationKey, 210.0, cts.Token);
        context.History.Should().ContainSingle();
    }

    // ── History reconstruction ────────────────────────────────────────────

    [Fact]
    public async Task UserChat_MapsToUserRole()
    {
        GivenEvents(UserChat(Now.AddMinutes(-1), "jazz please"));

        var context = await AssembleAsync();

        context.History.Should().ContainSingle();
        context.History[0].Role.Should().Be(ConversationMessage.UserRole).And.Be("user");
        context.History[0].Content.Should().Be("jazz please");
    }

    [Fact]
    public async Task AiReply_MapsToModelRole()
    {
        GivenEvents(
            UserChat(Now.AddMinutes(-2), "jazz"),
            AiReply(Now.AddMinutes(-1), "Here are some jazz picks"));

        var context = await AssembleAsync();

        context.History.Should().HaveCount(2);
        context.History[1].Role.Should().Be(ConversationMessage.ModelRole).And.Be("model");
        context.History[1].Content.Should().Be("Here are some jazz picks");
    }

    [Fact]
    public async Task TrackEventsAndSuggestions_AreExcludedFromHistory()
    {
        GivenEvents(
            UserChat(Now.AddMinutes(-5), "jazz"),
            AiReply(Now.AddMinutes(-4), "Here you go"),
            Suggestions(Now.AddMinutes(-4)),
            TrackAdded(Now.AddMinutes(-3), "So What", "Miles Davis"),
            TrackYouTube(Now.AddMinutes(-2), "Naima", "Coltrane"));

        var context = await AssembleAsync();

        context.History.Select(m => (m.Role, m.Content)).Should().Equal(
            ("user", "jazz"),
            ("model", "Here you go"));
    }

    [Fact]
    public async Task History_PreservesContentVerbatim()
    {
        GivenEvents(UserChat(Now.AddMinutes(-1), "  spaced  jazz  "));

        var context = await AssembleAsync();

        context.History[0].Content.Should().Be("  spaced  jazz  ");
    }

    // ── Preamble structure ────────────────────────────────────────────────

    [Fact]
    public async Task Preamble_IsByteIdenticalToLegacyFormat()
    {
        using var _ = new CultureScope(CultureInfo.InvariantCulture);
        GivenEvents(
            UserChat(At(10, 0), "jazz please"),
            AiReply(At(10, 1), "Here are some jazz picks"),
            Suggestions(At(10, 2)),
            TrackAdded(At(10, 3), "So What", "Miles Davis", "Kind of Blue", duration: 545),
            TrackYouTube(At(10, 5), "Naima", "John Coltrane"));

        var context = await AssembleAsync();

        context.Preamble.Should().Be(Lines(
            "[Tuesday 01 December 2026, 10:15 UTC]",
            "",
            "Full session history:",
            "- 10:00 — me: \"jazz please\"",
            "- 10:01 — Reasonic: \"Here are some jazz picks\"",
            "- 10:03 — me: added \"So What\" · Miles Davis · Kind of Blue",
            "- 10:05 — me: looked up \"Naima\" · John Coltrane on YouTube",
            "",
            "Since your last reply (10:01):",
            "- 10:03 — me: added \"So What\" · Miles Davis",
            "- 10:05 — me: looked up \"Naima\" · John Coltrane on YouTube",
            "→ ~13 min of music. 14 min has passed — I have most likely finished listening."));
    }

    [Fact]
    public async Task MixedModeHistory_RecommendDiscussRecommend_AppearsChronologically()
    {
        // Epic #65 AC-9: Recommend and Discuss turns share one sliding window and one conversation.
        using var _ = new CultureScope(CultureInfo.InvariantCulture);
        GivenEvents(
            UserChat(At(10, 0), "jazz please", ChatMode.Recommend),
            AiReply(At(10, 1), "Here are some jazz picks", ChatMode.Recommend),
            Suggestions(At(10, 1)),
            UserChat(At(10, 4), "why So What?", ChatMode.Discuss),
            AiReply(At(10, 5), "Because of its modal structure", ChatMode.Discuss),
            UserChat(At(10, 8), "now something faster", ChatMode.Recommend),
            AiReply(At(10, 9), "Try some bebop", ChatMode.Recommend));

        var context = await AssembleAsync();

        context.History.Select(m => (m.Role, m.Content)).Should().Equal(
            ("user", "jazz please"),
            ("model", "Here are some jazz picks"),
            ("user", "why So What?"),
            ("model", "Because of its modal structure"),
            ("user", "now something faster"),
            ("model", "Try some bebop"));
        context.Preamble.Should().Be(Lines(
            "[Tuesday 01 December 2026, 10:15 UTC]",
            "",
            "Full session history:",
            "- 10:00 — me: \"jazz please\"",
            "- 10:01 — Reasonic: \"Here are some jazz picks\"",
            "- 10:04 — me: \"why So What?\"",
            "- 10:05 — Reasonic: \"Because of its modal structure\"",
            "- 10:08 — me: \"now something faster\"",
            "- 10:09 — Reasonic: \"Try some bebop\""));
    }

    [Fact]
    public async Task Preamble_HeaderUsesInjectedClock()
    {
        using var _ = new CultureScope(CultureInfo.InvariantCulture);
        GivenEvents(UserChat(At(9, 0), "jazz"));

        var context = await AssembleAsync();

        context.Preamble.Should().Be(Lines(
            "[Tuesday 01 December 2026, 10:15 UTC]",
            "",
            "Full session history:",
            "- 09:00 — me: \"jazz\""));
    }

    [Fact]
    public async Task Preamble_ContainsSessionHistoryHeader()
    {
        GivenEvents(UserChat(Now.AddMinutes(-1), "jazz"));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain("Full session history:");
    }

    [Fact]
    public async Task Preamble_IncludesUserChatLine()
    {
        GivenEvents(UserChat(Now.AddMinutes(-1), "jazz please"));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain("me: \"jazz please\"");
    }

    [Fact]
    public async Task Preamble_TruncatesAiNarrativeLongerThan120Chars()
    {
        var longNarrative = new string('x', 200);
        GivenEvents(UserChat(Now.AddMinutes(-2), "jazz"), AiReply(Now.AddMinutes(-1), longNarrative));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain("...");
        context.Preamble.Should().NotContain(longNarrative);
    }

    [Fact]
    public async Task Preamble_DoesNotTruncateAiNarrativeOfExactly120Chars()
    {
        var narrative = new string('x', 120);
        GivenEvents(UserChat(Now.AddMinutes(-2), "jazz"), AiReply(Now.AddMinutes(-1), narrative));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain($"Reasonic: \"{narrative}\"");
        context.Preamble.Should().NotContain("...");
    }

    [Fact]
    public async Task Preamble_TruncatesAiNarrativeOf121CharsTo120PlusEllipsis()
    {
        var narrative = new string('x', 121);
        GivenEvents(UserChat(Now.AddMinutes(-2), "jazz"), AiReply(Now.AddMinutes(-1), narrative));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain($"Reasonic: \"{new string('x', 120)}...\"");
        context.Preamble.Should().NotContain(narrative);
    }

    [Fact]
    public async Task Preamble_TrimsTrailingWhitespaceOfExcerptBeforeEllipsis()
    {
        var narrative = new string('x', 119) + " tail";
        GivenEvents(UserChat(Now.AddMinutes(-2), "jazz"), AiReply(Now.AddMinutes(-1), narrative));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain($"Reasonic: \"{new string('x', 119)}...\"");
    }

    [Fact]
    public async Task Preamble_IncludesTrackAddedLineWithAlbum()
    {
        GivenEvents(
            UserChat(Now.AddMinutes(-3), "jazz"),
            AiReply(Now.AddMinutes(-2), "Here"),
            TrackAdded(Now.AddMinutes(-1), "So What", "Miles Davis", "Kind of Blue"));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain("added \"So What\" · Miles Davis · Kind of Blue");
    }

    [Fact]
    public async Task Preamble_IncludesTrackAddedLineWithoutAlbum()
    {
        using var _ = new CultureScope(CultureInfo.InvariantCulture);
        GivenEvents(
            UserChat(At(10, 0), "jazz"),
            AiReply(At(10, 1), "Here"),
            TrackAdded(At(10, 2), "So What", "Miles Davis"));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain($"- 10:02 — me: added \"So What\" · Miles Davis{NewLine}");
        context.Preamble.Should().NotContain("· null");
    }

    [Fact]
    public async Task Preamble_IncludesTrackYouTubeLine()
    {
        GivenEvents(
            UserChat(Now.AddMinutes(-3), "jazz"),
            AiReply(Now.AddMinutes(-2), "Here"),
            TrackYouTube(Now.AddMinutes(-1), "Naima", "Coltrane"));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain("looked up \"Naima\" · Coltrane on YouTube");
    }

    [Fact]
    public async Task Preamble_OmitsTrackSuggestionsEvents()
    {
        using var _ = new CultureScope(CultureInfo.InvariantCulture);
        GivenEvents(Suggestions(At(10, 0)));

        var context = await AssembleAsync();

        context.History.Should().BeEmpty();
        context.Preamble.Should().Be(Lines(
            "[Tuesday 01 December 2026, 10:15 UTC]",
            "",
            "Full session history:"));
    }

    // ── Since your last reply ─────────────────────────────────────────────

    [Fact]
    public async Task SinceLastReply_AbsentWhenNoTracksAfterAiReply()
    {
        GivenEvents(UserChat(Now.AddMinutes(-2), "jazz"), AiReply(Now.AddMinutes(-1), "Here"));

        var context = await AssembleAsync();

        context.Preamble.Should().NotContain("Since your last reply");
    }

    [Fact]
    public async Task SinceLastReply_AbsentWhenNoAiReplyYet()
    {
        GivenEvents(
            UserChat(Now.AddMinutes(-3), "jazz"),
            TrackAdded(Now.AddMinutes(-2), "So What", "Miles Davis"));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain("added \"So What\" · Miles Davis");
        context.Preamble.Should().NotContain("Since your last reply");
    }

    [Fact]
    public async Task SinceLastReply_AbsentWhenInteractionsOnlyPrecedeLastReply()
    {
        GivenEvents(
            UserChat(Now.AddMinutes(-4), "jazz"),
            TrackAdded(Now.AddMinutes(-3), "So What", "Miles Davis"),
            TrackYouTube(Now.AddMinutes(-2), "Naima", "Coltrane"),
            AiReply(Now.AddMinutes(-1), "Here"));

        var context = await AssembleAsync();

        context.Preamble.Should().NotContain("Since your last reply");
    }

    [Fact]
    public async Task SinceLastReply_PresentWhenTrackAddedAfterAiReply()
    {
        GivenEvents(
            UserChat(Now.AddMinutes(-3), "jazz"),
            AiReply(Now.AddMinutes(-2), "Here"),
            TrackAdded(Now.AddMinutes(-1), "So What", "Miles Davis"));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain("Since your last reply");
    }

    [Fact]
    public async Task SinceLastReply_PresentWhenTrackYouTubeAfterAiReply()
    {
        GivenEvents(
            UserChat(Now.AddMinutes(-3), "jazz"),
            AiReply(Now.AddMinutes(-2), "Here"),
            TrackYouTube(Now.AddMinutes(-1), "Naima", "Coltrane"));

        var context = await AssembleAsync();

        context.Preamble.Should().Contain("Since your last reply");
    }

    [Fact]
    public async Task SinceLastReply_ListsOnlyInteractionsAfterTheLastReply()
    {
        using var _ = new CultureScope(CultureInfo.InvariantCulture);
        GivenEvents(
            UserChat(At(10, 0), "jazz"),
            AiReply(At(10, 1), "First"),
            TrackAdded(At(10, 2), "Before", "Artist A", duration: 60),
            UserChat(At(10, 3), "more"),
            AiReply(At(10, 4), "Second"),
            Suggestions(At(10, 4)),
            TrackYouTube(At(10, 5), "After", "Artist B", duration: 120));

        var context = await AssembleAsync();

        var preamble = context.Preamble!;
        var since = preamble[preamble.IndexOf("Since your last reply", StringComparison.Ordinal)..];
        since.Should().Be(Lines(
            "Since your last reply (10:04):",
            "- 10:05 — me: looked up \"After\" · Artist B on YouTube",
            "→ ~2 min of music. 11 min has passed — I have most likely finished listening."));
    }

    [Fact]
    public async Task SinceLastReply_OmitsAlbumFromTrackAddedLine()
    {
        using var _ = new CultureScope(CultureInfo.InvariantCulture);
        GivenEvents(
            AiReply(At(10, 0), "Here"),
            TrackAdded(At(10, 1), "So What", "Miles Davis", "Kind of Blue", duration: 60));

        var context = await AssembleAsync();

        context.Preamble.Should().EndWith(Lines(
            "Since your last reply (10:00):",
            "- 10:01 — me: added \"So What\" · Miles Davis",
            "→ ~1 min of music. 15 min has passed — I have most likely finished listening."));
    }

    // ── Listening estimate ────────────────────────────────────────────────

    [Fact]
    public async Task ListeningEstimate_StillListeningWhenTrackDurationExceedsElapsed()
    {
        GivenEvents(
            UserChat(Now.AddSeconds(-15), "jazz"),
            AiReply(Now.AddSeconds(-10), "Here"),
            TrackAdded(Now.AddSeconds(-8), "So What", "Miles", duration: 3600));

        var context = await AssembleAsync();

        context.Preamble.Should().EndWith("→ ~60 min of music. 0 min has passed — I may still be listening to those tracks.");
    }

    [Fact]
    public async Task ListeningEstimate_FinishedWhenElapsedExceedsTrackDuration()
    {
        GivenEvents(
            UserChat(Now.AddHours(-1).AddSeconds(-5), "jazz"),
            AiReply(Now.AddHours(-1), "Here"),
            TrackAdded(Now.AddHours(-1).AddSeconds(2), "So What", "Miles", duration: 60));

        var context = await AssembleAsync();

        context.Preamble.Should().EndWith("→ ~1 min of music. 60 min has passed — I have most likely finished listening.");
    }

    [Fact]
    public async Task ListeningEstimate_FinishedWhenTrackDurationEqualsElapsed()
    {
        GivenEvents(
            AiReply(Now.AddSeconds(-120), "Here"),
            TrackAdded(Now.AddSeconds(-100), "So What", "Miles", duration: 120));

        var context = await AssembleAsync();

        context.Preamble.Should().EndWith("I have most likely finished listening.");
    }

    [Fact]
    public async Task ListeningEstimate_UsesDefaultDurationWhenTrackHasNoDuration()
    {
        // Reply 4 min ago, one track without duration: 210 s default < 240 s elapsed -> finished.
        GivenEvents(
            AiReply(Now.AddSeconds(-240), "Here"),
            TrackAdded(Now.AddSeconds(-230), "So What", "Miles", duration: null));

        var context = await AssembleAsync();

        context.Preamble.Should().EndWith("→ ~4 min of music. 4 min has passed — I have most likely finished listening.");
    }

    [Fact]
    public async Task ListeningEstimate_UsesCustomDefaultDurationSetting()
    {
        // Reply 4 min ago, one track without duration: 300 s custom default > 240 s elapsed -> still listening.
        GivenDefaultDuration(300.0);
        GivenEvents(
            AiReply(Now.AddSeconds(-240), "Here"),
            TrackAdded(Now.AddSeconds(-230), "So What", "Miles", duration: null));

        var context = await AssembleAsync();

        context.Preamble.Should().EndWith("→ ~5 min of music. 4 min has passed — I may still be listening to those tracks.");
    }

    [Fact]
    public async Task ListeningEstimate_SumsKnownAndDefaultDurations()
    {
        GivenDefaultDuration(300.0);
        GivenEvents(
            AiReply(Now.AddSeconds(-600), "Here"),
            TrackAdded(Now.AddSeconds(-590), "One", "Artist", duration: 60),
            TrackYouTube(Now.AddSeconds(-580), "Two", "Artist", duration: null));

        var context = await AssembleAsync();

        context.Preamble.Should().EndWith("→ ~6 min of music. 10 min has passed — I have most likely finished listening.");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-30.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public async Task ListeningEstimate_InvalidDefaultDurationFallsBackTo210(double configured)
    {
        GivenDefaultDuration(configured);
        GivenEvents(
            AiReply(Now.AddSeconds(-240), "Here"),
            TrackAdded(Now.AddSeconds(-230), "So What", "Miles", duration: null));

        var context = await AssembleAsync();

        context.Preamble.Should().EndWith("→ ~4 min of music. 4 min has passed — I have most likely finished listening.");
    }

    // ── SessionContext model ──────────────────────────────────────────────

    [Fact]
    public void SessionContext_ExposesHistoryAndPreamble()
    {
        IReadOnlyList<ConversationMessage> history = [ConversationMessage.Create("user", "hi")];

        var context = new SessionContext(history, "preamble");

        context.History.Should().BeSameAs(history);
        context.Preamble.Should().Be("preamble");
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private SessionContextAssembler CreateAssembler() => new(_repository, _settings, _clock);

    private Task<SessionContext> AssembleAsync() => CreateAssembler().AssembleAsync(PromptSetName);

    private void GivenEvents(params SessionEvent[] events) =>
        _repository.GetActiveEventsAsync(PromptSetName, Arg.Any<CancellationToken>())
            .Returns(events);

    private void GivenDefaultDuration(double seconds) =>
        _settings.GetDoubleAsync(DurationKey, 210.0, Arg.Any<CancellationToken>()).Returns(seconds);

    private static DateTimeOffset At(int hour, int minute) => new(2026, 12, 1, hour, minute, 0, TimeSpan.Zero);

    private static string Lines(params string[] lines) => string.Join(NewLine, lines);

    private SessionEvent UserChat(DateTimeOffset at, string content, ChatMode? chatMode = null) =>
        SessionEvent.CreateUserChat(_nextId++, at, PromptSetName, content, chatMode: chatMode);

    private SessionEvent AiReply(DateTimeOffset at, string content, ChatMode? chatMode = null) =>
        SessionEvent.CreateAiReply(_nextId++, at, PromptSetName, content, chatMode: chatMode);

    private SessionEvent Suggestions(DateTimeOffset at) =>
        SessionEvent.CreateTrackSuggestions(_nextId++, at, PromptSetName, "[{\"title\":\"x\"}]", aiReplyId: 1);

    private SessionEvent TrackAdded(
        DateTimeOffset at, string title, string artist, string? album = null, double? duration = null) =>
        SessionEvent.CreateTrackInteraction(
            _nextId++, SessionEventType.TrackAdded, at, PromptSetName, TrackIdentity.Create(title, artist, album), duration);

    private SessionEvent TrackYouTube(DateTimeOffset at, string title, string artist, double? duration = null) =>
        SessionEvent.CreateTrackInteraction(
            _nextId++, SessionEventType.TrackYouTube, at, PromptSetName, TrackIdentity.Create(title, artist), duration);

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

        public CultureScope(CultureInfo culture) => CultureInfo.CurrentCulture = culture;

        public void Dispose() => CultureInfo.CurrentCulture = _culture;
    }
}
