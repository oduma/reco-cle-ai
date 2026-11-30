using Reco.Api.DTOs;
using Reco.Api.Models;
using Reco.Api.Services;

namespace Reco.Api.Tests.Services;

/// <summary>
/// Verifies that RecommendationOrchestrationService enriches each returned
/// TrackSuggestion with an albumArtUrl from ILastFmGatewayService, and that the
/// Phase 21 promptSetName is forwarded to every session-history call.
/// </summary>
public class AlbumArtEnrichmentTests
{
    private static readonly TrackSuggestion TrackA = new("Kind of Blue",   "Miles Davis",   "Kind of Blue");
    private static readonly TrackSuggestion TrackB = new("A Love Supreme", "John Coltrane", null);

    private static OrchestrationHarness Harness(
        ILastFmGatewayService lastFm,
        IReadOnlyList<TrackSuggestion>? tracks = null,
        int aiReplyId = 1)
        => new(lastFm, tracks ?? [TrackA, TrackB], aiReplyId);

    private static ILastFmGatewayService LastFmReturningNull()
    {
        var lastFm = Substitute.For<ILastFmGatewayService>();
        lastFm.GetAlbumArtUrlAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<string?>(null));
        return lastFm;
    }

    // ── Tests ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Each_track_receives_albumArtUrl_from_lastfm()
    {
        var lastFm = Substitute.For<ILastFmGatewayService>();
        lastFm.GetAlbumArtUrlAsync("Miles Davis",   "Kind of Blue",   "Kind of Blue", Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<string?>("https://img/miles.jpg"));
        lastFm.GetAlbumArtUrlAsync("John Coltrane", "A Love Supreme", null,           Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<string?>(null));

        var response = await Harness(lastFm).CreateSut()
            .GetRecommendationsAsync("jazz", cancellationToken: default);

        var miles    = response.Suggestions.Single(t => t.Artist == "Miles Davis");
        var coltrane = response.Suggestions.Single(t => t.Artist == "John Coltrane");

        miles.AlbumArtUrl.Should().Be("https://img/miles.jpg");
        coltrane.AlbumArtUrl.Should().BeNull();
    }

    [Fact]
    public async Task LastFm_returning_null_for_all_tracks_does_not_break_response()
    {
        var response = await Harness(LastFmReturningNull()).CreateSut()
            .GetRecommendationsAsync("jazz", cancellationToken: default);

        response.Suggestions.Should().HaveCount(2);
        response.Suggestions.Should().AllSatisfy(t => t.AlbumArtUrl.Should().BeNull());
    }

    [Fact]
    public async Task Empty_track_list_does_not_call_lastfm()
    {
        var lastFm = Substitute.For<ILastFmGatewayService>();

        await Harness(lastFm, tracks: []).CreateSut()
            .GetRecommendationsAsync("jazz", cancellationToken: default);

        await lastFm.DidNotReceive().GetAlbumArtUrlAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LastFm_is_called_once_per_returned_track()
    {
        var lastFm = LastFmReturningNull();

        await Harness(lastFm).CreateSut().GetRecommendationsAsync("jazz", cancellationToken: default);

        await lastFm.Received(2).GetAlbumArtUrlAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    // ── Phase 9 ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task AiReplyEventId_is_returned_in_response()
    {
        var response = await Harness(LastFmReturningNull(), aiReplyId: 42).CreateSut()
            .GetRecommendationsAsync("jazz", cancellationToken: default);

        response.AiReplyEventId.Should().Be(42);
    }

    [Fact]
    public async Task LogTrackSuggestionsAsync_is_called_when_tracks_returned()
    {
        var h = Harness(LastFmReturningNull(), aiReplyId: 42);

        await h.CreateSut().GetRecommendationsAsync("jazz", cancellationToken: default);

        await h.SessionHistory.Received(1).LogTrackSuggestionsAsync(
            Arg.Any<IReadOnlyList<RawTrack>>(), Arg.Any<int>(), Arg.Any<string>());
    }

    // ── Phase 21: promptSetName forwarding ───────────────────────────────────

    [Fact]
    public async Task Active_promptSetName_is_forwarded_to_context_builder_and_session_history()
    {
        var h = Harness(LastFmReturningNull(), aiReplyId: 42);

        await h.CreateSut().GetRecommendationsAsync("jazz", mood: "noir", cancellationToken: default);

        const string name = OrchestrationHarness.ActivePromptSetName;
        await h.SessionCtxBuilder.Received(1).BuildAsync(name, Arg.Any<CancellationToken>());
        await h.SessionHistory.Received(1).LogUserChatAsync("jazz", Arg.Any<DateTimeOffset>(), name, "noir");
        await h.SessionHistory.Received(1).LogAiReplyAsync("narrative", Arg.Any<DateTimeOffset>(), name);
        await h.SessionHistory.Received(1).LogTrackSuggestionsAsync(
            Arg.Is<IReadOnlyList<RawTrack>>(r =>
                r.Count == 2 &&
                r[0] == new RawTrack("Kind of Blue", "Miles Davis", "Kind of Blue") &&
                r[1] == new RawTrack("A Love Supreme", "John Coltrane", null)),
            42, name);
        await h.SessionHistory.Received(1).SetActiveReplyIdAsync(42, name);
    }

    [Fact]
    public async Task Explicit_promptSetName_overrides_active_set_and_is_forwarded()
    {
        var h = Harness(LastFmReturningNull(), aiReplyId: 7);

        await h.CreateSut().GetRecommendationsAsync("jazz", promptSetName: "Explicit Set", cancellationToken: default);

        await h.PromptSets.DidNotReceive().GetActivePromptSetNameAsync();
        await h.SessionCtxBuilder.Received(1).BuildAsync("Explicit Set", Arg.Any<CancellationToken>());
        await h.SessionHistory.Received(1).LogUserChatAsync("jazz", Arg.Any<DateTimeOffset>(), "Explicit Set", null);
        await h.SessionHistory.Received(1).LogAiReplyAsync(Arg.Any<string>(), Arg.Any<DateTimeOffset>(), "Explicit Set");
        await h.SessionHistory.Received(1).LogTrackSuggestionsAsync(Arg.Any<IReadOnlyList<RawTrack>>(), 7, "Explicit Set");
        await h.SessionHistory.Received(1).SetActiveReplyIdAsync(7, "Explicit Set");
    }
}
