// HTTP contract tests for /api/diary (Epic #2 FR-5.3, AC-8).

using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Reco.Infrastructure.Persistence.Entities;

namespace Reco.Api.Tests.Controllers;

public sealed class DiaryHttpTests : HttpTestBase
{
    private const string EntryUrl = "/api/diary/entry";

    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private static string Day(int offsetFromToday) =>
        Today.AddDays(offsetFromToday).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static SessionEventEntity Event(
        int dayOffset, string content, string eventType = "user-chat", string? mood = null,
        int hour = 10, string promptSet = "Default") => new()
    {
        EventType = eventType,
        Timestamp = Today.AddDays(dayOffset).ToDateTime(new TimeOnly(hour, 0), DateTimeKind.Utc)
            .ToString("O", CultureInfo.InvariantCulture),
        Content = content,
        Mood = mood,
        PromptSetName = promptSet,
    };

    private Task SeedEventsAsync(params SessionEventEntity[] events) =>
        Factory.SeedAsync(db => db.SessionEvents.AddRange(events));

    private Task SeedCachedEntryAsync(int dayOffset, string content, DateTimeOffset createdAt) =>
        Factory.SeedAsync(db => db.DiaryEntries.Add(new DiaryEntryEntity
        {
            Date = Day(dayOffset),
            Content = content,
            CreatedAt = createdAt.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
        }));

    private Task<DiaryEntryEntity?> StoredEntryAsync(int dayOffset) =>
        Factory.QueryAsync(db => db.DiaryEntries.AsNoTracking().FirstOrDefaultAsync(e => e.Date == Day(dayOffset)));

    private Task<HttpResponseMessage> PostEntryAsync(string date, bool force = false, string? provider = null) =>
        PostJsonAsync(EntryUrl, new { date, force, provider });

    private static async Task<(string Content, bool IsFromCache, DateTimeOffset GeneratedAt)> ShouldBeEntryAsync(
        HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal("content", "isFromCache", "generatedAt");
        return (json.GetProperty("content").GetString()!,
                json.GetProperty("isFromCache").GetBoolean(),
                json.GetProperty("generatedAt").GetDateTimeOffset());
    }

    private void GeminiReturns(string content) =>
        Factory.Gemini.GenerateDiaryEntryAsync(default!, default, default).ReturnsForAnyArgs(content);

    private void OllamaReturns(string content) =>
        Factory.Ollama.GenerateDiaryEntryAsync(default!, default, default).ReturnsForAnyArgs(content);

    // ── GET active-dates ─────────────────────────────────────────────────────

    [Fact]
    public async Task ActiveDates_Returns200_AscendingDistinctUserChatDaysBeforeToday()
    {
        await SeedEventsAsync(
            Event(-1, "late night prompt", hour: 22),
            Event(-1, "morning prompt", hour: 8),
            Event(-5, "older prompt", promptSet: "Other set"),
            Event(-3, "assistant reply", eventType: "ai-reply"),
            Event(0, "today's prompt"));

        var response = await Client.GetAsync("/api/diary/active-dates");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.EnumerateArray().Select(e => e.GetString()).Should().Equal(Day(-5), Day(-1));
    }

    [Fact]
    public async Task ActiveDates_NoActivity_Returns200_EmptyArray()
    {
        var response = await Client.GetAsync("/api/diary/active-dates");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetArrayLength().Should().Be(0);
    }

    // ── POST entry: validation ───────────────────────────────────────────────

    [Theory]
    [InlineData("not-a-date")]
    [InlineData("2025/04/01")]
    public async Task Entry_MalformedDate_Returns400WithError(string date)
    {
        await ShouldBeErrorAsync(await PostEntryAsync(date), HttpStatusCode.BadRequest);
        await Factory.Gemini.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task Entry_TodayOrFutureDate_Returns400WithError(int dayOffset)
    {
        await SeedEventsAsync(Event(dayOffset, "a prompt"));

        await ShouldBeErrorAsync(await PostEntryAsync(Day(dayOffset)), HttpStatusCode.BadRequest);
        await Factory.Gemini.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);
    }

    // Rejected by [Required] model validation before the controller runs (unchanged by the rewrite).
    [Fact]
    public async Task Entry_MissingDate_Returns400ValidationProblem()
    {
        await ShouldBeValidationProblemAsync(await PostJsonAsync(EntryUrl, new { force = false }), "Date");
    }

    [Fact]
    public async Task Entry_PastDayWithoutUserPrompts_Returns422WithError()
    {
        await SeedEventsAsync(Event(-2, "assistant reply", eventType: "ai-reply"));

        var message = await ShouldBeErrorAsync(await PostEntryAsync(Day(-2)), HttpStatusCode.UnprocessableEntity);

        message.Should().Be($"No conversation data found for {Day(-2)}.");
        await Factory.Gemini.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);
    }

    // ── POST entry: cache ────────────────────────────────────────────────────

    [Fact]
    public async Task Entry_CacheHit_ReturnsCachedEntry_WithoutCallingAnyGateway()
    {
        var createdAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        await SeedEventsAsync(Event(-1, "a prompt"));
        await SeedCachedEntryAsync(-1, "Cached diary.", createdAt);

        var entry = await ShouldBeEntryAsync(await PostEntryAsync(Day(-1), provider: "inner-shout"));

        entry.Should().Be(("Cached diary.", true, createdAt));
        await Factory.Gemini.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);
        await Factory.Ollama.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);
    }

    [Fact]
    public async Task Entry_CacheMiss_GeneratesWithGemini_FormatsPrompt_PersistsAndThenServesFromCache()
    {
        await SeedEventsAsync(
            Event(-1, "second prompt", mood: "noir", hour: 14),
            Event(-1, "first prompt", mood: "normal", hour: 9),
            Event(-1, "assistant reply", eventType: "ai-reply", hour: 12));
        GeminiReturns("Fresh diary.");

        var before = DateTimeOffset.UtcNow;
        var entry = await ShouldBeEntryAsync(await PostEntryAsync(Day(-1), provider: "gemini"));

        entry.Content.Should().Be("Fresh diary.");
        entry.IsFromCache.Should().BeFalse();
        entry.GeneratedAt.Should().BeOnOrAfter(before.AddSeconds(-1));

        var expectedPrompt = string.Join(Environment.NewLine,
            $"Date: {Day(-1)}",
            "",
            "User's music exploration prompts throughout this day:",
            "",
            $"- {LocalTime(-1, 9)}: first prompt",
            $"- {LocalTime(-1, 14)} [noir]: second prompt");
        await Factory.Gemini.Received(1).GenerateDiaryEntryAsync(expectedPrompt, null, Arg.Any<CancellationToken>());
        await Factory.Ollama.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);

        (await StoredEntryAsync(-1))!.Content.Should().Be("Fresh diary.");

        var cached = await ShouldBeEntryAsync(await PostEntryAsync(Day(-1)));
        cached.Content.Should().Be("Fresh diary.");
        cached.IsFromCache.Should().BeTrue();
        await Factory.Gemini.Received(1).GenerateDiaryEntryAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Entry_ForcedRegeneration_IgnoresCache_AndOverwritesStoredEntry()
    {
        await SeedEventsAsync(Event(-1, "a prompt"));
        await SeedCachedEntryAsync(-1, "Old diary.", new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        GeminiReturns("Regenerated diary.");

        var entry = await ShouldBeEntryAsync(await PostEntryAsync(Day(-1), force: true));

        entry.Content.Should().Be("Regenerated diary.");
        entry.IsFromCache.Should().BeFalse();
        await Factory.Gemini.Received(1).GenerateDiaryEntryAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>());
        (await StoredEntryAsync(-1))!.Content.Should().Be("Regenerated diary.");
    }

    // ── POST entry: provider routing ─────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("gemini")]
    [InlineData("something-unknown")]
    public async Task Entry_GeminiOrUnknownProvider_RoutesToGeminiWithDefaultModel(string? provider)
    {
        await SeedEventsAsync(Event(-1, "a prompt"));
        GeminiReturns("Gemini diary.");

        var entry = await ShouldBeEntryAsync(await PostEntryAsync(Day(-1), provider: provider));

        entry.Content.Should().Be("Gemini diary.");
        await Factory.Gemini.Received(1).GenerateDiaryEntryAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>());
        await Factory.Ollama.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);
    }

    [Theory]
    [InlineData("inner-whisper", "OLLAMA_WHISPER_MODEL", "whisper-test:1b")]
    [InlineData("inner-shout", "OLLAMA_SHOUT_MODEL", "shout-test:2b")]
    public async Task Entry_InnerVoiceProvider_RoutesToOllamaWithConfiguredModel(
        string provider, string modelKey, string model)
    {
        var configured = await PutJsonAsync("/api/settings",
            new { settings = new Dictionary<string, string?> { [modelKey] = model } });
        configured.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await SeedEventsAsync(Event(-1, "a prompt"));
        OllamaReturns("Ollama diary.");

        var entry = await ShouldBeEntryAsync(await PostEntryAsync(Day(-1), provider: provider));

        entry.Content.Should().Be("Ollama diary.");
        entry.IsFromCache.Should().BeFalse();
        await Factory.Ollama.Received(1).GenerateDiaryEntryAsync(Arg.Any<string>(), model, Arg.Any<CancellationToken>());
        await Factory.Gemini.DidNotReceiveWithAnyArgs().GenerateDiaryEntryAsync(default!, default, default);
    }

    [Theory]
    [InlineData("inner-whisper", "llama3.1:8b")]
    [InlineData("inner-shout", "gemma4:e4b")]
    public async Task Entry_InnerVoiceProvider_UsesSeededDefaultModel(string provider, string model)
    {
        await SeedEventsAsync(Event(-1, "a prompt"));
        OllamaReturns("Ollama diary.");

        (await PostEntryAsync(Day(-1), provider: provider)).StatusCode.Should().Be(HttpStatusCode.OK);

        await Factory.Ollama.Received(1).GenerateDiaryEntryAsync(Arg.Any<string>(), model, Arg.Any<CancellationToken>());
    }

    private static string LocalTime(int dayOffset, int hour) =>
        new DateTimeOffset(Today.AddDays(dayOffset).ToDateTime(new TimeOnly(hour, 0)), TimeSpan.Zero)
            .ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
}
