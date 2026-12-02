// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #49, Epic #3 FR-1.6 - FR-1.7):
//   Server-side AvoidedArtistsFilter.Filter on the LLM tracks. The user chat is always logged. A non-blank
//   narrative stores the ai-reply, assigns open events to its block, evicts FIFO blocks beyond
//   SESSION_MEMORY_SIZE, stores suggestions + permanent history (trimmed to RECOMMENDATION_HISTORY_MAX_ROWS)
//   when there are tracks, sets the active reply, commits once and dispatches RecommendationsGeneratedEvent
//   plus the session events. A blank narrative stores no ai-reply and returns AiReplyEventId 0.
// -----------------------------------------------------------------------------
using Reco.Domain.Recommendations;
using Reco.Domain.Recommendations.Events;
using Reco.Domain.SessionHistory;
using Reco.Domain.SessionHistory.Events;
using Reco.Domain.SettingsAndPrompts;
using static Reco.Application.Tests.Recommendations.RecommendationsHarness;

namespace Reco.Application.Tests.Recommendations;

public class GetRecommendationsPersistenceTests
{
    private readonly RecommendationsHarness _h = new();

    // ── Server-side avoid filter ──────────────────────────────────────────

    [Fact]
    public async Task AvoidedArtists_AreFilteredOutServerSide()
    {
        _h.GivenString(AppSettingKeys.AvoidedArtists, "kenny g");
        _h.GivenGemini(Narrative, Track("Songbird", " Kenny G "), Track("So What", "Miles Davis"), Track("Silhouette", "KENNY G"));

        var result = await _h.SendAsync();

        result.Tracks.Select(t => t.Title).Should().Equal("So What");
        await _h.Sessions.Received(1).AddSuggestionsAsync(
            AiReplyId, "Default",
            Arg.Is<IReadOnlyList<TrackIdentity>>(l => l.Count == 1 && l[0].Title == "So What"),
            Arg.Any<CancellationToken>());
        _h.Dispatched.Single().OfType<RecommendationsGeneratedEvent>().Single().TrackCount.Should().Be(1);
    }

    // ── Happy path persistence ────────────────────────────────────────────

    [Fact]
    public async Task NonBlankNarrative_PersistsInOrderAndCommitsOnce()
    {
        var result = await _h.SendAsync(mood: "cosmic");

        result.AiReplyEventId.Should().Be(AiReplyId);
        result.Mode.Should().Be(ChatMode.Recommend);
        _h.AddedEvents.Should().HaveCount(2);
        var chat = _h.AddedEvents[0];
        chat.EventType.Should().Be(SessionEventType.UserChat);
        chat.Content.Should().Be("jazz");
        chat.Mood.Should().Be(Mood.Cosmic);
        chat.ChatMode.Should().Be(ChatMode.Recommend);
        chat.Id.Should().Be(0);
        var reply = _h.AddedEvents[1];
        reply.EventType.Should().Be(SessionEventType.AiReply);
        reply.Content.Should().Be(Narrative);
        reply.PromptSetName.Should().Be("Default");
        reply.ChatMode.Should().Be(ChatMode.Recommend);

        Received.InOrder(() =>
        {
            _h.Sessions.AddEventAsync(Arg.Any<SessionEvent>(), Arg.Any<CancellationToken>());
            _h.Sessions.AddEventAsync(Arg.Any<SessionEvent>(), Arg.Any<CancellationToken>());
            _h.Sessions.AssignOpenEventsToBlockAsync(AiReplyId, "Default", Arg.Any<CancellationToken>());
            _h.Sessions.GetSessionAsync("Default", Arg.Any<CancellationToken>());
            _h.Sessions.AddSuggestionsAsync(AiReplyId, "Default", Arg.Any<IReadOnlyList<TrackIdentity>>(), Arg.Any<CancellationToken>());
            _h.History.AppendAsync(Arg.Any<IEnumerable<RecommendationHistoryEntry>>(), Arg.Any<CancellationToken>());
            _h.History.TrimAsync(10_000, Arg.Any<CancellationToken>());
            _h.Sessions.SaveActiveReplyAsync(Arg.Is<ListeningSession>(s => s.ActiveReplyId == AiReplyId), Arg.Any<CancellationToken>());
            _h.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
            _h.Dispatcher.DispatchAsync(Arg.Any<IEnumerable<Domain.Common.IDomainEvent>>(), Arg.Any<CancellationToken>());
        });
        await _h.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Tracks_AreAppendedToPermanentHistoryAndTrimmedToConfiguredMax()
    {
        _h.GivenInt(AppSettingKeys.RecommendationHistoryMaxRows, 50);
        _h.GivenGemini(Narrative, Track("So What", "Miles Davis", "Kind of Blue"), Track("Naima", "John Coltrane"));
        List<RecommendationHistoryEntry> appended = [];
        await _h.History.AppendAsync(
            Arg.Do<IEnumerable<RecommendationHistoryEntry>>(e => appended.AddRange(e)), Arg.Any<CancellationToken>());

        await _h.SendAsync();

        appended.Select(e => e.Track).Should().Equal(Track("So What", "Miles Davis", "Kind of Blue"), Track("Naima", "John Coltrane"));
        appended.Should().OnlyContain(e => e.Id == 0 && e.RecordedAt == Now);
        await _h.History.Received(1).TrimAsync(50, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DispatchesRecommendationsGeneratedAndSessionEvents_ThenClearsThem()
    {
        ListeningSession? session = null;
        _h.Sessions.GetSessionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => session = ListeningSession.Restore("Default", null, [AiReplyId]));

        await _h.SendAsync(provider: "inner-shout");

        var events = _h.Dispatched.Should().ContainSingle().Subject;
        events.Should().HaveCount(2);
        events[0].Should().Be(new RecommendationsGeneratedEvent("Default", ProviderPreference.InnerShout, 1, AiReplyId, Now));
        events[1].Should().Be(new ActiveReplyChangedEvent("Default", null, AiReplyId, Now));
        session!.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task ActiveReplyAlreadyCurrent_DispatchesOnlyRecommendationsGenerated()
    {
        _h.Sessions.GetSessionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ListeningSession.Restore("Default", AiReplyId, [AiReplyId]));

        await _h.SendAsync();

        _h.Dispatched.Single().Should().ContainSingle().Which.Should().BeOfType<RecommendationsGeneratedEvent>();
    }

    // ── FIFO eviction ─────────────────────────────────────────────────────

    [Fact]
    public async Task WithinMemoryCapacity_DoesNotDeactivateBlocks()
    {
        _h.GivenSession(1, 2, AiReplyId);

        await _h.SendAsync();

        await _h.Sessions.DidNotReceiveWithAnyArgs().DeactivateBlocksAsync(default!, default!, default);
    }

    [Fact]
    public async Task BeyondMemoryCapacity_DeactivatesOldestBlocks()
    {
        _h.GivenInt(AppSettingKeys.SessionMemorySize, 2);
        _h.GivenSession(3, 9, 15, AiReplyId);

        await _h.SendAsync();

        await _h.Sessions.Received(1).DeactivateBlocksAsync(
            "Default", Arg.Is<IReadOnlyCollection<int>>(b => b.SequenceEqual(new[] { 3, 9 })), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NegativeMemorySize_IsTreatedAsZero()
    {
        _h.GivenInt(AppSettingKeys.SessionMemorySize, -1);
        _h.GivenSession(5, AiReplyId);

        await _h.SendAsync();

        await _h.Sessions.Received(1).DeactivateBlocksAsync(
            "Default", Arg.Is<IReadOnlyCollection<int>>(b => b.SequenceEqual(new[] { 5, AiReplyId })), Arg.Any<CancellationToken>());
    }

    // ── No tracks ─────────────────────────────────────────────────────────

    [Fact]
    public async Task NoTracks_StoresReplyButNoSuggestionsOrHistory()
    {
        _h.GivenGemini(Narrative);

        var result = await _h.SendAsync();

        result.AiReplyEventId.Should().Be(AiReplyId);
        await _h.Sessions.DidNotReceiveWithAnyArgs().AddSuggestionsAsync(default, default!, default!, default);
        await _h.History.DidNotReceiveWithAnyArgs().AppendAsync(default!, default);
        await _h.History.DidNotReceiveWithAnyArgs().TrimAsync(default, default);
        await _h.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _h.Dispatched.Single().OfType<RecommendationsGeneratedEvent>().Single().TrackCount.Should().Be(0);
    }

    // ── Blank narrative ───────────────────────────────────────────────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankNarrative_LogsChatOnlyAndReturnsZeroReplyId(string narrative)
    {
        _h.GivenGemini(narrative, Track("So What", "Miles Davis"));

        var result = await _h.SendAsync();

        result.AiReplyEventId.Should().Be(0);
        result.Mode.Should().Be(ChatMode.Recommend);
        result.Narrative.Should().Be(narrative);
        result.Tracks.Should().ContainSingle();
        _h.AddedEvents.Should().ContainSingle().Which.EventType.Should().Be(SessionEventType.UserChat);
        await _h.Sessions.DidNotReceiveWithAnyArgs().AssignOpenEventsToBlockAsync(default, default!, default);
        await _h.Sessions.DidNotReceiveWithAnyArgs().GetSessionAsync(default!, default);
        await _h.Sessions.DidNotReceiveWithAnyArgs().AddSuggestionsAsync(default, default!, default!, default);
        await _h.Sessions.DidNotReceiveWithAnyArgs().SaveActiveReplyAsync(default!, default);
        await _h.History.DidNotReceiveWithAnyArgs().AppendAsync(default!, default);
        await _h.UnitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
        _h.Dispatched.Should().BeEmpty();
    }

    [Fact]
    public async Task UseSessionFalse_StillPersistsUnderItsOwnName()
    {
        _h.GivenActiveName("Solo");
        _h.GivenPromptSet("Solo", useSession: false);

        await _h.SendAsync();

        _h.AddedEvents.Should().HaveCount(2).And.OnlyContain(e => e.PromptSetName == "Solo");
        await _h.Sessions.Received(1).AssignOpenEventsToBlockAsync(AiReplyId, "Solo", Arg.Any<CancellationToken>());
        await _h.Sessions.DidNotReceiveWithAnyArgs().GetActiveEventsAsync(default!, default);
    }
}
