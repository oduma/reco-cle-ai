// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #71, Epic #65 FR-6, AC-5 .. AC-9):
//   var mode = ChatMode.From(request.Mode) is the first statement of Handle (invalid -> DomainException,
//   zero port calls). Discuss mode:
//     - system instruction = BuildSystemInstruction(range, PromptDefaults.DiscussResponseFormatAppendix);
//     - active tracks: UseSession -> session.ActiveReplyId -> GetSuggestionsAsync (non-empty wins), else
//       request.ActiveTracks, else none; UseSession == false never reads session state for them;
//     - enriched prompt = preamble + environment + ActiveRecommendationsBlock + mood + prompt (no no-repeat
//       block, no avoid block, no GetRecentAsync, no AVOIDED_ARTISTS read);
//     - tracks stripped to [], Message null, no avoid filter / enricher / Clementine / album art / cache;
//     - user-chat and ai-reply logged with ChatMode.Discuss, blocks assigned, FIFO eviction, one commit;
//       no suggestions, no permanent history, no active reply change, no domain event dispatch.
// -----------------------------------------------------------------------------
using Reco.Application.LibraryIntegration.Exceptions;
using Reco.Application.SessionHistory;
using Reco.Domain.Common;
using Reco.Domain.Recommendations;
using Reco.Domain.SessionHistory;
using Reco.Domain.SettingsAndPrompts;
using static Reco.Application.Tests.Recommendations.RecommendationsHarness;

namespace Reco.Application.Tests.Recommendations;

public class GetRecommendationsDiscussModeTests
{
    private const string ActiveHeader =
        "The user currently has the following recommended tracks displayed on screen:\n";

    private const int StoredActiveReplyId = 5;

    private readonly RecommendationsHarness _h = new();

    // ── Mode validation ───────────────────────────────────────────────────

    [Theory]
    [InlineData("invalid")]
    [InlineData("chat")]
    public async Task InvalidMode_ThrowsDomainExceptionBeforeAnyPortCall(string mode)
    {
        var act = () => _h.SendAsync(mode: mode);

        await act.Should().ThrowAsync<DomainException>();
        _h.PromptSets.ReceivedCalls().Should().BeEmpty();
        _h.SettingsRepository.ReceivedCalls().Should().BeEmpty();
        _h.Settings.ReceivedCalls().Should().BeEmpty();
        _h.Sessions.ReceivedCalls().Should().BeEmpty();
        _h.History.ReceivedCalls().Should().BeEmpty();
        _h.Cache.ReceivedCalls().Should().BeEmpty();
        _h.Gemini.ReceivedCalls().Should().BeEmpty();
        _h.Ollama.ReceivedCalls().Should().BeEmpty();
        _h.Library.ReceivedCalls().Should().BeEmpty();
        _h.AlbumArt.ReceivedCalls().Should().BeEmpty();
        _h.UnitOfWork.ReceivedCalls().Should().BeEmpty();
        _h.Dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" RECOMMEND ")]
    public async Task NullBlankOrRecommendMode_ResolvesToRecommend(string? mode)
    {
        var result = await _h.SendAsync(mode: mode);

        result.Mode.Should().Be(ChatMode.Recommend);
        _h.GeminiArgs()[2].Should().Be(ExpectedSystemInstruction());
        result.Tracks.Should().ContainSingle().Which.Title.Should().Be("So What");
        _h.AddedEvents.Should().HaveCount(2).And.OnlyContain(e => ChatMode.Recommend.Equals(e.ChatMode));
    }

    [Theory]
    [InlineData("discuss")]
    [InlineData(" DISCUSS ")]
    public async Task DiscussMode_IsCaseAndWhitespaceInsensitive(string mode)
    {
        var result = await _h.SendAsync(mode: mode);

        result.Mode.Should().Be(ChatMode.Discuss);
    }

    // ── System instruction ────────────────────────────────────────────────

    [Fact]
    public async Task Discuss_UsesDiscussAppendixWithSubstitutedRange()
    {
        _h.GivenInt(AppSettingKeys.RecommendationMinTracks, 3);
        _h.GivenInt(AppSettingKeys.RecommendationMaxTracks, 7);

        await _h.DiscussAsync();

        var instruction = (string)_h.GeminiArgs()[2]!;
        instruction.Should().Be(ExpectedDiscussSystemInstruction(3, 7));
        instruction.Should().EndWith(PromptDefaults.DiscussResponseFormatAppendix)
            .And.NotContain(PromptDefaults.ResponseFormatAppendix);
    }

    // ── Active tracks resolution ──────────────────────────────────────────

    [Fact]
    public async Task SessionSuggestionsOfStoredActiveReply_WinOverRequestTracks_AfterRewind()
    {
        // The stored active reply (5) is not the newest block (AiReplyId): the user rewound to it.
        _h.GivenSessionWithActiveReply(StoredActiveReplyId, StoredActiveReplyId, 9, AiReplyId);
        _h.GivenSuggestions(StoredActiveReplyId, [Track("So What", "Miles Davis", "Kind of Blue"), Track("Naima", "John Coltrane")]);
        _h.GivenSuggestions(AiReplyId, [Track("Newest", "Someone")]);

        await _h.DiscussAsync(activeTracks: [Track("From Client", "Browser")]);

        _h.GeminiPrompt().Should().Be(
            ActiveHeader
            + "- Miles Davis — So What (Kind of Blue)\n"
            + "- John Coltrane — Naima\n\n"
            + "jazz");
        await _h.Sessions.Received(1).GetSuggestionsAsync(StoredActiveReplyId, Arg.Any<CancellationToken>());
        await _h.Sessions.DidNotReceive().GetSuggestionsAsync(AiReplyId, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NullOrEmptySessionSuggestions_FallBackToRequestTracks(bool storedIsEmpty)
    {
        _h.GivenSessionWithActiveReply(StoredActiveReplyId, StoredActiveReplyId, AiReplyId);
        _h.GivenSuggestions(StoredActiveReplyId, storedIsEmpty ? [] : null);

        await _h.DiscussAsync(activeTracks: [Track("Blue in Green", "Bill Evans", "Kind of Blue")]);

        _h.GeminiPrompt().Should().Be(ActiveHeader + "- Bill Evans — Blue in Green (Kind of Blue)\n\njazz");
    }

    [Fact]
    public async Task NoStoredActiveReply_UsesRequestTracksWithoutReadingSuggestions()
    {
        _h.GivenSessionWithActiveReply(null, AiReplyId);

        await _h.DiscussAsync(activeTracks: [Track("Naima", "John Coltrane")]);

        _h.GeminiPrompt().Should().Be(ActiveHeader + "- John Coltrane — Naima\n\njazz");
        await _h.Sessions.DidNotReceiveWithAnyArgs().GetSuggestionsAsync(default, default);
    }

    [Fact]
    public async Task UseSessionFalse_UsesRequestTracksAndNeverReadsSessionStateForThem()
    {
        _h.GivenPromptSet("Default", useSession: false);
        _h.GivenSessionWithActiveReply(StoredActiveReplyId, StoredActiveReplyId, AiReplyId);
        _h.GivenSuggestions(StoredActiveReplyId, [Track("Stored", "Server")]);

        await _h.DiscussAsync(activeTracks: [Track("Naima", "John Coltrane", "Giant Steps")]);

        _h.GeminiPrompt().Should().Be(ActiveHeader + "- John Coltrane — Naima (Giant Steps)\n\njazz");
        await _h.Sessions.DidNotReceiveWithAnyArgs().GetSuggestionsAsync(default, default);
        await _h.Sessions.DidNotReceiveWithAnyArgs().GetActiveEventsAsync(default!, default);
        // The single session read is the post-reply FIFO eviction, not active-track resolution.
        await _h.Sessions.Received(1).GetSessionAsync("Default", Arg.Any<CancellationToken>());
        Received.InOrder(() =>
        {
            _h.Gemini.GetRecommendationAsync(
                Arg.Any<string>(), Arg.Any<IReadOnlyList<Application.LibraryIntegration.Models.ConversationMessage>>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
            _h.Sessions.GetSessionAsync("Default", Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task UseSessionFalse_WithBlankNarrative_NeverTouchesSessionState()
    {
        _h.GivenPromptSet("Default", useSession: false);
        _h.GivenGemini("  ");

        await _h.DiscussAsync(activeTracks: [Track("Naima", "John Coltrane")]);

        await _h.Sessions.DidNotReceiveWithAnyArgs().GetSessionAsync(default!, default);
        await _h.Sessions.DidNotReceiveWithAnyArgs().GetSuggestionsAsync(default, default);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NoTracksAnywhere_OmitsTheBlock(bool requestIsEmptyList)
    {
        _h.GivenSessionWithActiveReply(StoredActiveReplyId, StoredActiveReplyId, AiReplyId);
        _h.GivenSuggestions(StoredActiveReplyId, []);

        await _h.DiscussAsync(activeTracks: requestIsEmptyList ? [] : null);

        _h.GeminiPrompt().Should().Be("jazz");
    }

    [Fact]
    public async Task UseSessionFalse_NoRequestTracks_OmitsTheBlock()
    {
        _h.GivenPromptSet("Default", useSession: false);

        await _h.DiscussAsync();

        _h.GeminiPrompt().Should().Be("jazz");
    }

    // ── Enriched prompt composition ───────────────────────────────────────

    [Fact]
    public async Task Discuss_SkipsNoRepeatAndAvoidBlocks()
    {
        _h.GivenRecentHistory(Track("Naima", "John Coltrane"));
        _h.GivenString(AppSettingKeys.AvoidedArtists, "Kenny G");

        await _h.DiscussAsync();

        _h.GeminiPrompt().Should().Be("jazz");
        await _h.History.DidNotReceiveWithAnyArgs().GetRecentAsync(default, default);
        await _h.Settings.DidNotReceive().GetStringAsync(
            SettingKey.Create(AppSettingKeys.AvoidedArtists), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FullDiscussPrompt_WithoutPreamble_HasExactFormat()
    {
        _h.GivenPromptSet("Default", useSession: false);

        await _h.DiscussAsync(
            prompt: "why these?", mood: "noir", location: "In Oslo.", weather: "Snowing.",
            activeTracks: [Track("So What", "Miles Davis", "Kind of Blue")]);

        _h.GeminiPrompt().Should().Be(
            "In Oslo. Snowing.\n\n"
            + ActiveHeader + "- Miles Davis — So What (Kind of Blue)\n\n"
            + PromptDefaults.MoodAnnotationNoir + "\n\n"
            + "why these?");
        _h.AddedEvents.Single(e => e.EventType == SessionEventType.UserChat).Mood.Should().Be(Mood.Noir);
    }

    [Fact]
    public async Task FullDiscussPrompt_WithPreamble_HasExactFormatAndForwardsHistory()
    {
        _h.GivenActiveEvents(
            SessionEvent.CreateUserChat(1, Earlier, "Default", "jazz", chatMode: ChatMode.Recommend),
            SessionEvent.CreateAiReply(2, Earlier.AddMinutes(1), "Default", "Try Miles.", chatMode: ChatMode.Recommend));
        _h.GivenSessionWithActiveReply(2, 2);
        _h.GivenSuggestions(2, [Track("So What", "Miles Davis")]);
        var expected = await new SessionContextAssembler(_h.Sessions, _h.Settings, _h.Clock).AssembleAsync("Default");

        await _h.DiscussAsync(prompt: "tell me more", mood: "poetic", location: "In Oslo.");

        var args = _h.GeminiArgs();
        args[0].Should().Be(
            expected.Preamble + "\n\n"
            + "In Oslo.\n\n"
            + ActiveHeader + "- Miles Davis — So What\n\n"
            + PromptDefaults.MoodAnnotationPoetic + "\n\n"
            + "My question: tell me more");
        ((IReadOnlyList<Application.LibraryIntegration.Models.ConversationMessage>)args[1]!).Should().Equal(expected.History);
    }

    // ── Defensive stripping and skip paths ────────────────────────────────

    [Fact]
    public async Task LlmReturnsTracks_AreStrippedAndEveryTrackPathIsSkipped()
    {
        _h.GivenInt(AppSettingKeys.SessionMemorySize, 2);
        ListeningSession? session = null;
        _h.Sessions.GetSessionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => session = ListeningSession.Restore("Default", StoredActiveReplyId, [3, StoredActiveReplyId, 15, AiReplyId]));
        _h.GivenSuggestions(StoredActiveReplyId, [Track("So What", "Miles Davis")]);
        _h.GivenLibrary(Local("So What", "Miles Davis"));
        _h.GivenString(AppSettingKeys.AvoidedArtists, "Miles Davis");
        _h.GivenGemini(
            Narrative,
            Track("So What", "Miles Davis", "Kind of Blue"), Track("Naima", "John Coltrane"), Track("Alabama", "John Coltrane"));

        var result = await _h.DiscussAsync();

        result.Mode.Should().Be(ChatMode.Discuss);
        result.Narrative.Should().Be(Narrative);
        result.Tracks.Should().BeEmpty();
        result.Message.Should().BeNull();
        result.AiReplyEventId.Should().Be(AiReplyId);

        // Logged with the mode, in the shared sliding window.
        _h.AddedEvents.Select(e => (e.EventType, e.ChatMode)).Should().Equal(
            (SessionEventType.UserChat, ChatMode.Discuss),
            (SessionEventType.AiReply, ChatMode.Discuss));
        await _h.Sessions.Received(1).AssignOpenEventsToBlockAsync(AiReplyId, "Default", Arg.Any<CancellationToken>());
        await _h.Sessions.Received(1).DeactivateBlocksAsync(
            "Default", Arg.Is<IReadOnlyCollection<int>>(b => b.SequenceEqual(new[] { 3, StoredActiveReplyId })),
            Arg.Any<CancellationToken>());
        await _h.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        // Skip paths: library, art, cache, suggestions, permanent history, active reply and events.
        _h.Library.ReceivedCalls().Should().BeEmpty();
        _h.AlbumArt.ReceivedCalls().Should().BeEmpty();
        _h.Cache.ReceivedCalls().Should().BeEmpty();
        await _h.Sessions.DidNotReceiveWithAnyArgs().AddSuggestionsAsync(default, default!, default!, default);
        await _h.History.DidNotReceiveWithAnyArgs().AppendAsync(default!, default);
        await _h.History.DidNotReceiveWithAnyArgs().TrimAsync(default, default);
        await _h.Sessions.DidNotReceiveWithAnyArgs().SaveActiveReplyAsync(default!, default);
        _h.Dispatcher.ReceivedCalls().Should().BeEmpty();
        _h.Dispatched.Should().BeEmpty();
        session!.ActiveReplyId.Should().Be(StoredActiveReplyId);
        session.DomainEvents.Should().BeEmpty();

        // Settings that only serve the skipped paths are never read.
        await _h.Settings.DidNotReceive().GetIntAsync(
            SettingKey.Create(AppSettingKeys.RecommendationSuggestionCacheMinutes), Arg.Any<int>(), Arg.Any<CancellationToken>());
        await _h.Settings.DidNotReceive().GetIntAsync(
            SettingKey.Create(AppSettingKeys.RecommendationHistoryMaxRows), Arg.Any<int>(), Arg.Any<CancellationToken>());
        await _h.Settings.DidNotReceive().GetDoubleAsync(
            SettingKey.Create(AppSettingKeys.ClementineMatchThreshold), Arg.Any<double>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Discuss_PersistsInOrder_CommitsOnceAndDispatchesNothing()
    {
        // Without a session the only session read is the post-reply eviction, which keeps the order unambiguous.
        _h.GivenPromptSet("Default", useSession: false);

        await _h.DiscussAsync();

        Received.InOrder(() =>
        {
            _h.Sessions.AddEventAsync(Arg.Any<SessionEvent>(), Arg.Any<CancellationToken>());
            _h.Sessions.AddEventAsync(Arg.Any<SessionEvent>(), Arg.Any<CancellationToken>());
            _h.Sessions.AssignOpenEventsToBlockAsync(AiReplyId, "Default", Arg.Any<CancellationToken>());
            _h.Sessions.GetSessionAsync("Default", Arg.Any<CancellationToken>());
            _h.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>());
        });
        await _h.Sessions.DidNotReceiveWithAnyArgs().DeactivateBlocksAsync(default!, default!, default);
        _h.Dispatcher.ReceivedCalls().Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankNarrative_LogsChatOnly_ReturnsZeroReplyIdAndNullMessage(string narrative)
    {
        _h.GivenGemini(narrative, Track("So What", "Miles Davis"));

        var result = await _h.DiscussAsync();

        result.AiReplyEventId.Should().Be(0);
        result.Message.Should().BeNull();
        result.Mode.Should().Be(ChatMode.Discuss);
        result.Tracks.Should().BeEmpty();
        result.Narrative.Should().Be(narrative);
        var chat = _h.AddedEvents.Should().ContainSingle().Subject;
        chat.EventType.Should().Be(SessionEventType.UserChat);
        chat.ChatMode.Should().Be(ChatMode.Discuss);
        await _h.Sessions.DidNotReceiveWithAnyArgs().AssignOpenEventsToBlockAsync(default, default!, default);
        await _h.UnitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
        _h.Library.ReceivedCalls().Should().BeEmpty();
        _h.Cache.ReceivedCalls().Should().BeEmpty();
        _h.Dispatched.Should().BeEmpty();
    }

    // ── Routing ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Discuss_Gemini_RoutesWithDiscussInstruction()
    {
        var result = await _h.DiscussAsync(provider: "gemini");

        _h.GeminiArgs()[2].Should().Be(ExpectedDiscussSystemInstruction());
        _h.GeminiArgs()[3].Should().BeNull();
        _h.Ollama.ReceivedCalls().Should().BeEmpty();
        result.ProviderUsed.Should().Be(ProviderPreference.Gemini);
        result.UsedFallback.Should().BeFalse();
        result.Mode.Should().Be(ChatMode.Discuss);
    }

    [Theory]
    [InlineData("inner-whisper", "llama3.1:8b")]
    [InlineData("inner-shout", "gemma4:e4b")]
    public async Task Discuss_LocalVoices_RouteToOllamaWithDiscussInstruction(string provider, string model)
    {
        var result = await _h.DiscussAsync(provider: provider);

        var args = _h.OllamaArgs();
        args[2].Should().Be(ExpectedDiscussSystemInstruction());
        args[3].Should().Be(model);
        _h.Gemini.ReceivedCalls().Should().BeEmpty();
        result.ProviderUsed.Should().Be(ProviderPreference.From(provider));
        result.UsedFallback.Should().BeFalse();
        result.Mode.Should().Be(ChatMode.Discuss);
        result.Tracks.Should().BeEmpty();
        result.Message.Should().BeNull();
    }

    [Fact]
    public async Task Discuss_OllamaTransientFailure_FallsBackToGemini()
    {
        _h.GivenOllamaThrows(new LlmProviderException("Ollama", "refused", isTransientConnectionFailure: true));

        var result = await _h.DiscussAsync(provider: "inner-shout");

        _h.GeminiArgs()[2].Should().Be(ExpectedDiscussSystemInstruction());
        result.ProviderUsed.Should().Be(ProviderPreference.Gemini);
        result.UsedFallback.Should().BeTrue();
        result.Mode.Should().Be(ChatMode.Discuss);
        result.Tracks.Should().BeEmpty();
        result.Message.Should().BeNull();
    }

    // ── Recommend never uses active tracks ────────────────────────────────

    [Fact]
    public async Task Recommend_IgnoresActiveTracksAndNeverReadsSuggestions()
    {
        _h.GivenSessionWithActiveReply(StoredActiveReplyId, StoredActiveReplyId, AiReplyId);
        _h.GivenSuggestions(StoredActiveReplyId, [Track("Stored", "Server")]);

        var result = await _h.SendAsync(mode: "recommend", activeTracks: [Track("Naima", "John Coltrane")]);

        _h.GeminiPrompt().Should().Be("jazz");
        result.Mode.Should().Be(ChatMode.Recommend);
        await _h.Sessions.DidNotReceiveWithAnyArgs().GetSuggestionsAsync(default, default);
    }
}
