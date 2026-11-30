using Reco.Api.Models;
using Reco.Api.Services;

namespace Reco.Api.Tests.Services;

public class SessionContextBuilderTests
{
    private const string PromptSetName = "Context Set";

    private static SessionContextBuilder Build(
        IReadOnlyList<SessionEvent> events,
        MemoryStatus? memoryStatus = null,
        double defaultTrackDuration = 210.0)
        => Build(events, out _, memoryStatus, defaultTrackDuration);

    private static SessionContextBuilder Build(
        IReadOnlyList<SessionEvent> events,
        out ISessionHistoryService session,
        MemoryStatus? memoryStatus = null,
        double defaultTrackDuration = 210.0)
    {
        session = Substitute.For<ISessionHistoryService>();
        // Stubbed only for the scoped prompt set: an unforwarded name would yield no events.
        session.GetActiveEventsAsync(PromptSetName)
               .Returns(Task.FromResult(events));
        session.GetMemoryStatusAsync(PromptSetName)
               .Returns(Task.FromResult(memoryStatus ?? new MemoryStatus(0, 25)));

        var settings = Substitute.For<IAppSettingsService>();
        settings.GetDoubleAsync("SESSION_DEFAULT_TRACK_DURATION_SECONDS", Arg.Any<double>())
                .Returns(Task.FromResult(defaultTrackDuration));

        return new SessionContextBuilder(session, settings);
    }

    // ── Empty log ─────────────────────────────────────────────────────────

    [Fact]
    public async Task Empty_log_returns_null_preamble_and_empty_history()
    {
        var context = await Build([]).BuildAsync(PromptSetName);

        context.Preamble.Should().BeNull();
        context.History.Should().BeEmpty();
    }

    [Fact]
    public async Task Empty_log_passes_through_memory_status()
    {
        var context = await Build([], memoryStatus: new MemoryStatus(7, 25)).BuildAsync(PromptSetName);

        context.MemoryStatus.Used.Should().Be(7);
        context.MemoryStatus.Total.Should().Be(25);
    }

    // ── Phase 21: promptSetName scoping ──────────────────────────────────

    [Fact]
    public async Task PromptSetName_is_forwarded_to_session_history_queries()
    {
        var builder = Build(Events(E("user-chat", content: "jazz")), out var session,
                            memoryStatus: new MemoryStatus(3, 25));

        var context = await builder.BuildAsync(PromptSetName);

        await session.Received(1).GetActiveEventsAsync(PromptSetName);
        await session.Received(1).GetMemoryStatusAsync(PromptSetName);
        await session.DidNotReceive().GetActiveEventsAsync(Arg.Is<string>(n => n != PromptSetName));
        await session.DidNotReceive().GetMemoryStatusAsync(Arg.Is<string>(n => n != PromptSetName));
        context.History.Should().ContainSingle();
        context.MemoryStatus.Used.Should().Be(3);
    }

    // ── History reconstruction ────────────────────────────────────────────

    [Fact]
    public async Task User_chat_maps_to_user_role_turn()
    {
        var events = Events(
            E("user-chat", content: "jazz please"));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.History.Should().ContainSingle();
        context.History[0].Role.Should().Be("user");
        context.History[0].Text.Should().Be("jazz please");
    }

    [Fact]
    public async Task Ai_reply_maps_to_model_role_turn()
    {
        var events = Events(
            E("user-chat", content: "jazz"),
            E("ai-reply",  content: "Here are some jazz picks"));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.History.Should().HaveCount(2);
        context.History[1].Role.Should().Be("model");
        context.History[1].Text.Should().Be("Here are some jazz picks");
    }

    [Fact]
    public async Task Track_events_are_excluded_from_history()
    {
        var events = Events(
            E("user-chat",     content: "jazz"),
            E("ai-reply",      content: "Here you go"),
            E("track-added",   artist: "Miles Davis", title: "So What"),
            E("track-youtube", artist: "Coltrane",    title: "Naima"));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.History.Should().HaveCount(2);
    }

    // ── Preamble structure ────────────────────────────────────────────────

    [Fact]
    public async Task Preamble_contains_session_history_header()
    {
        var context = await Build(Events(E("user-chat", content: "jazz"))).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("Full session history:");
    }

    [Fact]
    public async Task Preamble_includes_user_chat_line()
    {
        var context = await Build(Events(E("user-chat", content: "jazz please"))).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("me: \"jazz please\"");
    }

    [Fact]
    public async Task Preamble_truncates_ai_narrative_longer_than_120_chars()
    {
        var longNarrative = new string('x', 200);
        var events = Events(
            E("user-chat", content: "jazz"),
            E("ai-reply",  content: longNarrative));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("...");
        context.Preamble.Should().NotContain(longNarrative);
    }

    [Fact]
    public async Task Preamble_does_not_truncate_ai_narrative_at_or_below_120_chars()
    {
        var shortNarrative = new string('x', 120);
        var events = Events(
            E("user-chat", content: "jazz"),
            E("ai-reply",  content: shortNarrative));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().NotContain("...");
    }

    [Fact]
    public async Task Preamble_includes_track_added_line_with_album()
    {
        var events = Events(
            E("user-chat",   content: "jazz"),
            E("ai-reply",    content: "Here"),
            E("track-added", artist: "Miles Davis", album: "Kind of Blue", title: "So What"));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("added \"So What\" · Miles Davis · Kind of Blue");
    }

    [Fact]
    public async Task Preamble_includes_track_added_line_without_album()
    {
        var events = Events(
            E("user-chat",   content: "jazz"),
            E("ai-reply",    content: "Here"),
            E("track-added", artist: "Miles Davis", title: "So What"));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("added \"So What\" · Miles Davis");
        context.Preamble.Should().NotContain("· null");
    }

    [Fact]
    public async Task Preamble_includes_track_youtube_line()
    {
        var events = Events(
            E("user-chat",     content: "jazz"),
            E("ai-reply",      content: "Here"),
            E("track-youtube", artist: "Coltrane", title: "Naima"));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("looked up \"Naima\" · Coltrane on YouTube");
    }

    // ── Since your last reply ─────────────────────────────────────────────

    [Fact]
    public async Task Since_last_reply_absent_when_no_tracks_after_ai_reply()
    {
        var events = Events(
            E("user-chat", content: "jazz"),
            E("ai-reply",  content: "Here"));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().NotContain("Since your last reply");
    }

    [Fact]
    public async Task Since_last_reply_present_when_track_added_after_ai_reply()
    {
        var aiTime = DateTimeOffset.UtcNow.AddMinutes(-2);
        var events = Events(
            E("user-chat",   at: aiTime.AddMinutes(-1), content: "jazz"),
            E("ai-reply",    at: aiTime,                content: "Here"),
            E("track-added", at: aiTime.AddMinutes(1),  artist: "Miles Davis", title: "So What"));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("Since your last reply");
    }

    [Fact]
    public async Task Since_last_reply_present_when_track_youtube_after_ai_reply()
    {
        var aiTime = DateTimeOffset.UtcNow.AddMinutes(-2);
        var events = Events(
            E("user-chat",     at: aiTime.AddMinutes(-1), content: "jazz"),
            E("ai-reply",      at: aiTime,                content: "Here"),
            E("track-youtube", at: aiTime.AddMinutes(1),  artist: "Coltrane", title: "Naima"));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("Since your last reply");
    }

    // ── Listening estimate ────────────────────────────────────────────────

    [Fact]
    public async Task Listening_estimate_still_listening_when_track_duration_exceeds_elapsed()
    {
        // AI replied 10 seconds ago; track is 1 hour long → still listening
        var aiTime = DateTimeOffset.UtcNow.AddSeconds(-10);
        var events = Events(
            E("user-chat",   at: aiTime.AddSeconds(-5), content: "jazz"),
            E("ai-reply",    at: aiTime,                content: "Here"),
            E("track-added", at: aiTime.AddSeconds(2),  artist: "Miles", title: "So What", duration: 3600));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("I may still be listening to those tracks.");
    }

    [Fact]
    public async Task Listening_estimate_finished_when_elapsed_exceeds_track_duration()
    {
        // AI replied 1 hour ago; track is 1 minute long → finished
        var aiTime = DateTimeOffset.UtcNow.AddHours(-1);
        var events = Events(
            E("user-chat",   at: aiTime.AddSeconds(-5), content: "jazz"),
            E("ai-reply",    at: aiTime,                content: "Here"),
            E("track-added", at: aiTime.AddSeconds(2),  artist: "Miles", title: "So What", duration: 60));

        var context = await Build(events).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("I have most likely finished listening.");
    }

    [Fact]
    public async Task Listening_estimate_uses_default_duration_when_track_has_no_duration()
    {
        // AI replied 10 seconds ago; track has no duration, default is 300s → still listening
        var aiTime = DateTimeOffset.UtcNow.AddSeconds(-10);
        var events = Events(
            E("user-chat",   at: aiTime.AddSeconds(-5), content: "jazz"),
            E("ai-reply",    at: aiTime,                content: "Here"),
            E("track-added", at: aiTime.AddSeconds(2),  artist: "Miles", title: "So What", duration: null));

        var context = await Build(events, defaultTrackDuration: 300.0).BuildAsync(PromptSetName);

        context.Preamble.Should().Contain("I may still be listening to those tracks.");
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private static IReadOnlyList<SessionEvent> Events(params SessionEvent[] items) => items;

    private static int _nextId = 1;

    private static SessionEvent E(
        string eventType,
        DateTimeOffset? at = null,
        string? content = null,
        string? artist = null,
        string? album = null,
        string? title = null,
        double? duration = null)
        => new(
            _nextId++,
            eventType,
            at ?? DateTimeOffset.UtcNow.AddMinutes(-1),
            "me",
            content,
            artist,
            album,
            title,
            duration,
            IsActive: true,
            ConversationBlock: null,
            Mood: null);
}
