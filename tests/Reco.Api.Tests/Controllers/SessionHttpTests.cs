// HTTP contract tests for /api/session (Epic #3 FR-6, AC-11): legacy routes, camelCase payloads and
// status codes, exercised end to end over the real MediatR handlers and EF Core repositories.

using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reco.Application.LibraryIntegration.Models;
using Reco.Domain.Recommendations;

namespace Reco.Api.Tests.Controllers;

public sealed class SessionHttpTests : HttpTestBase
{
    private const string EventsUrl = "/api/session/events";
    private const string MemoryUrl = "/api/session/memory";
    private const string HistoryUrl = "/api/session/history";
    private const string ActiveReplyUrl = "/api/session/active-reply";

    /// <summary>Runs one Gemini-backed recommendation and returns its ai-reply event id.</summary>
    private async Task<int> RecommendAsync(string prompt = "jazz", string? mood = null)
    {
        Factory.Gemini.GetRecommendationAsync(default!, default!, default, default, default).ReturnsForAnyArgs(
            new LlmRecommendationResult("Here is jazz", [TrackIdentity.Create("So What", "Miles Davis", "Kind of Blue")]));
        var response = await PostJsonAsync("/api/recommendations", new { prompt, mood });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await ReadJsonAsync(response)).GetProperty("aiReplyEventId").GetInt32();
    }

    /// <summary>Runs one Gemini-backed Discuss turn and returns its ai-reply event id.</summary>
    private async Task<int> DiscussAsync(string prompt = "thoughts?")
    {
        Factory.Gemini.GetRecommendationAsync(default!, default!, default, default, default).ReturnsForAnyArgs(
            new LlmRecommendationResult("Let's talk", [TrackIdentity.Create("Ignored", "Track")]));
        var response = await PostJsonAsync("/api/recommendations", new { prompt, mode = "discuss" });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.GetProperty("mode").GetString().Should().Be("discuss");
        return json.GetProperty("aiReplyEventId").GetInt32();
    }

    private async Task<int?> ActiveReplyIdAsync()
    {
        var active = (await GetJsonAsync(HistoryUrl)).GetProperty("activeReplyId");
        return active.ValueKind == JsonValueKind.Null ? null : active.GetInt32();
    }

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        var response = await Client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await ReadJsonAsync(response);
    }

    // ── POST events ──────────────────────────────────────────────────────────

    [Theory]
    [InlineData("track-added")]
    [InlineData("TRACK-YOUTUBE")]
    public async Task PostEvent_Valid_Returns204_AndStoresTheEvent(string eventType)
    {
        var response = await PostJsonAsync(EventsUrl, new
        {
            eventType, artist = "Kavinsky", album = "OutRun", title = "Nightcall", durationSeconds = 120.5,
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Factory.QueryAsync(db => db.SessionEvents.AsNoTracking()
                .CountAsync(e => e.Title == "Nightcall" && e.EventType == eventType.ToLowerInvariant())))
            .Should().Be(1);
    }

    [Theory]
    [InlineData("user-chat")]
    [InlineData("bogus")]
    public async Task PostEvent_DisallowedEventType_Returns400WithTheLegacyError(string eventType)
    {
        var response = await PostJsonAsync(EventsUrl, new { eventType, artist = "A", title = "T" });

        (await ShouldBeErrorAsync(response, HttpStatusCode.BadRequest))
            .Should().Be("eventType must be one of: track-added, track-youtube");
    }

    [Fact]
    public async Task PostEvent_NegativeDuration_Returns400WithError()
    {
        var response = await PostJsonAsync(EventsUrl, new { eventType = "track-added", artist = "A", title = "T", durationSeconds = -1 });

        (await ShouldBeErrorAsync(response, HttpStatusCode.BadRequest))
            .Should().Be("title and artist are required and durationSeconds must not be negative.");
    }

    [Fact]
    public async Task PostEvent_MissingTitle_Returns400ValidationProblem()
    {
        var response = await PostJsonAsync(EventsUrl, new { eventType = "track-added", artist = "A" });

        await ShouldBeValidationProblemAsync(response, "Title");
    }

    // ── memory ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetMemory_Returns200_UsedAndTotal_CountingAiReplies()
    {
        var before = await GetJsonAsync(MemoryUrl);
        PropertyNames(before).Should().Equal("used", "total");
        before.GetProperty("used").GetInt32().Should().Be(0);
        before.GetProperty("total").GetInt32().Should().Be(25);

        await RecommendAsync();

        (await GetJsonAsync(MemoryUrl)).GetProperty("used").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task GetMemory_ActiveSetWithoutSession_Returns0Of0()
    {
        (await PostJsonAsync("/api/prompt-sets", new { name = "Stateless", useSession = false, recommendationPrompt = "x" }))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        (await PutJsonAsync("/api/prompt-sets/active", new { name = "Stateless" })).IsSuccessStatusCode.Should().BeTrue();

        var json = await GetJsonAsync(MemoryUrl);

        json.GetProperty("used").GetInt32().Should().Be(0);
        json.GetProperty("total").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task DeleteMemory_Returns204_AndClearsHistoryAndActiveReply()
    {
        await RecommendAsync();

        var response = await Client.DeleteAsync(MemoryUrl);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetJsonAsync(MemoryUrl)).GetProperty("used").GetInt32().Should().Be(0);
        var history = await GetJsonAsync(HistoryUrl);
        history.GetProperty("turns").GetArrayLength().Should().Be(0);
        history.GetProperty("activeReplyId").ValueKind.Should().Be(JsonValueKind.Null);
    }

    // ── history ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetHistory_Empty_Returns200WithNoTurnsAndNullActiveReply()
    {
        var json = await GetJsonAsync(HistoryUrl);

        PropertyNames(json).Should().Equal("turns", "activeReplyId");
        json.GetProperty("turns").GetArrayLength().Should().Be(0);
        json.GetProperty("activeReplyId").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task GetHistory_Returns200_WithUserAndModelTurns_InTheLegacyShape()
    {
        var replyId = await RecommendAsync("jazz", "poetic");

        var json = await GetJsonAsync(HistoryUrl);

        json.GetProperty("activeReplyId").GetInt32().Should().Be(replyId);
        var turns = json.GetProperty("turns").EnumerateArray().ToList();
        turns.Should().HaveCount(2);
        PropertyNames(turns[0]).Should().Equal("role", "text", "timestamp", "eventId", "hasSuggestions", "mood", "mode");
        turns[0].GetProperty("role").GetString().Should().Be("user");
        turns[0].GetProperty("text").GetString().Should().Be("jazz");
        turns[0].GetProperty("mood").GetString().Should().Be("poetic");
        turns[0].GetProperty("hasSuggestions").GetBoolean().Should().BeFalse();
        turns[0].GetProperty("mode").GetString().Should().Be("recommend");
        turns[1].GetProperty("role").GetString().Should().Be("model");
        turns[1].GetProperty("text").GetString().Should().Be("Here is jazz");
        turns[1].GetProperty("eventId").GetInt32().Should().Be(replyId);
        turns[1].GetProperty("hasSuggestions").GetBoolean().Should().BeTrue();
        turns[1].GetProperty("mood").ValueKind.Should().Be(JsonValueKind.Null);
        turns[1].GetProperty("timestamp").GetDateTimeOffset().Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5));
    }

    // ── reply suggestions ────────────────────────────────────────────────────

    [Fact]
    public async Task GetSuggestions_UnknownReply_Returns404WithTheLegacyError()
    {
        var response = await Client.GetAsync("/api/session/reply/999/suggestions");

        (await ShouldBeErrorAsync(response, HttpStatusCode.NotFound)).Should().Be("No suggestions found for reply 999.");
    }

    [Fact]
    public async Task GetSuggestions_KnownReply_Returns200WithTracksAndNullMessage()
    {
        var replyId = await RecommendAsync();

        var json = await GetJsonAsync($"/api/session/reply/{replyId}/suggestions");

        PropertyNames(json).Should().Equal("suggestions", "message");
        json.GetProperty("message").ValueKind.Should().Be(JsonValueKind.Null);
        var track = json.GetProperty("suggestions").EnumerateArray().Single();
        PropertyNames(track).Should().Equal(
            "title", "artist", "album", "inLocalLibrary", "filePath", "albumArtUrl", "durationSeconds");
        track.GetProperty("title").GetString().Should().Be("So What");
        track.GetProperty("artist").GetString().Should().Be("Miles Davis");
        track.GetProperty("album").GetString().Should().Be("Kind of Blue");
    }

    // ── active reply ─────────────────────────────────────────────────────────

    [Fact]
    public async Task SetActiveReply_KnownReply_Returns204_AndIsReturnedByHistory()
    {
        var first = await RecommendAsync("first");
        await RecommendAsync("second");

        var response = await PostJsonAsync(ActiveReplyUrl, new { replyId = first });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetJsonAsync(HistoryUrl)).GetProperty("activeReplyId").GetInt32().Should().Be(first);
    }

    [Fact]
    public async Task SetActiveReply_UnknownReply_Returns404WithTheLegacyError()
    {
        var response = await PostJsonAsync(ActiveReplyUrl, new { replyId = 4242 });

        (await ShouldBeErrorAsync(response, HttpStatusCode.NotFound)).Should().Be("Active AI reply 4242 not found.");
    }

    // ── chat mode (Epic #65 FR-7, AC-8, AC-9, AC-10) ─────────────────────────

    [Fact]
    public async Task ActiveReply_RecommendThenTwoDiscussTurns_StaysOnTheRecommendReply()
    {
        var recommendId = await RecommendAsync();
        await DiscussAsync("first thoughts");
        await DiscussAsync("second thoughts");

        (await ActiveReplyIdAsync()).Should().Be(recommendId);
    }

    [Fact]
    public async Task ActiveReply_RewoundToAnOlderRecommendReply_SurvivesADiscussTurn()
    {
        var older = await RecommendAsync("older");
        await RecommendAsync("newer");
        (await PostJsonAsync(ActiveReplyUrl, new { replyId = older })).StatusCode.Should().Be(HttpStatusCode.NoContent);

        await DiscussAsync();

        (await ActiveReplyIdAsync()).Should().Be(older);
    }

    [Fact]
    public async Task ActiveReply_FreshPromptSetWithOnlyDiscussTurns_IsNull()
    {
        (await PostJsonAsync("/api/prompt-sets", new { name = "Talkative", useSession = true, recommendationPrompt = "x" }))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        (await PutJsonAsync("/api/prompt-sets/active", new { name = "Talkative" })).IsSuccessStatusCode.Should().BeTrue();

        await DiscussAsync("one");
        await DiscussAsync("two");

        var history = await GetJsonAsync(HistoryUrl);
        history.GetProperty("turns").GetArrayLength().Should().Be(4);
        history.GetProperty("activeReplyId").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task GetHistory_TurnsCarryTheirMode_AndHasSuggestionsOnlyForTheRecommendBatch()
    {
        var recommendId = await RecommendAsync("jazz");
        var discussId = await DiscussAsync("why jazz?");

        var turns = (await GetJsonAsync(HistoryUrl)).GetProperty("turns").EnumerateArray().ToList();

        turns.Select(t => t.GetProperty("mode").GetString()).Should().Equal("recommend", "recommend", "discuss", "discuss");
        turns.Select(t => t.GetProperty("role").GetString()).Should().Equal("user", "model", "user", "model");
        turns[1].GetProperty("eventId").GetInt32().Should().Be(recommendId);
        turns[1].GetProperty("hasSuggestions").GetBoolean().Should().BeTrue();
        turns[3].GetProperty("eventId").GetInt32().Should().Be(discussId);
        turns[3].GetProperty("hasSuggestions").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task GetHistory_LegacyRowsWithANullChatMode_AreReportedAsRecommend()
    {
        await DiscussAsync("legacy");
        (await Factory.QueryAsync(db => db.SessionEvents.AsNoTracking().Select(e => e.ChatMode).ToListAsync()))
            .Should().OnlyContain(m => m == "discuss");
        await Factory.SeedAsync(db =>
        {
            foreach (var e in db.SessionEvents)
            {
                e.ChatMode = null;
            }
        });

        var turns = (await GetJsonAsync(HistoryUrl)).GetProperty("turns").EnumerateArray().ToList();

        turns.Should().HaveCount(2);
        turns.Select(t => t.GetProperty("mode").GetString()).Should().Equal("recommend", "recommend");
    }

    [Fact]
    public async Task SessionMemory_MixedModes_EvictOldestFirstAcrossModes()
    {
        (await PutJsonAsync("/api/settings", new { settings = new Dictionary<string, string?> { ["SESSION_MEMORY_SIZE"] = "2" } }))
            .IsSuccessStatusCode.Should().BeTrue();

        await RecommendAsync("r1");
        await DiscussAsync("d1");
        await RecommendAsync("r2");
        await DiscussAsync("d2");

        var turns = (await GetJsonAsync(HistoryUrl)).GetProperty("turns").EnumerateArray().ToList();
        turns.Where(t => t.GetProperty("role").GetString() == "user").Select(t => t.GetProperty("text").GetString())
            .Should().Equal("r2", "d2");
        turns.Select(t => t.GetProperty("mode").GetString()).Should().Equal("recommend", "recommend", "discuss", "discuss");
        (await GetJsonAsync(MemoryUrl)).GetProperty("used").GetInt32().Should().Be(2);

        await RecommendAsync("r3");

        turns = (await GetJsonAsync(HistoryUrl)).GetProperty("turns").EnumerateArray().ToList();
        turns.Where(t => t.GetProperty("role").GetString() == "user").Select(t => t.GetProperty("text").GetString())
            .Should().Equal("d2", "r3");
    }
}
