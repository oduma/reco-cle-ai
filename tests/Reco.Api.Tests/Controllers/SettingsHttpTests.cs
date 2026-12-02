// HTTP contract tests for /api/settings (Epic #2 FR-5.1, AC-6).

using System.Net;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reco.Application.SettingsAndPrompts.Settings;

namespace Reco.Api.Tests.Controllers;

public sealed class SettingsHttpTests : HttpTestBase
{
    private async Task<Dictionary<string, string?>> GetSettingsAsync()
    {
        var response = await Client.GetAsync("/api/settings");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await ReadJsonAsync(response);
        PropertyNames(json).Should().Equal("settings");

        var result = new Dictionary<string, string?>();
        foreach (var entry in json.GetProperty("settings").EnumerateArray())
        {
            PropertyNames(entry).Should().Equal("key", "value");
            result[entry.GetProperty("key").GetString()!] = entry.GetProperty("value").GetString();
        }

        return result;
    }

    [Fact]
    public async Task Get_Returns200_WithEveryStoredSetting_ApiKeysUnmasked()
    {
        var settings = await GetSettingsAsync();

        settings.Should().Contain("GEMINI_API_KEY", ReasonicApiFactory.GeminiApiKey);
        settings.Should().Contain("GEMINI_MODEL", "gemini-2.5-pro");
        settings.Should().Contain("DEEZER_BASE_URL", "https://api.deezer.com/search/album");
        settings.Keys.Should().NotContain(key => key.StartsWith("LASTFM", StringComparison.OrdinalIgnoreCase),
            "Epic #83: LASTFM_API_KEY is never seeded, even when still present in configuration");
        settings.Should().Contain("ACTIVE_PROMPT_SET_NAME", "Default");

        var storedKeys = await Factory.QueryAsync(db => db.AppSettings.Select(s => s.Key).ToListAsync());
        settings.Keys.Should().BeEquivalentTo(storedKeys);
    }

    [Fact]
    public async Task GetDefaults_Returns200_FlatDictionaryMatchingAppSettingDefaults()
    {
        var response = await Client.GetAsync("/api/settings/defaults");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.ValueKind.Should().Be(JsonValueKind.Object);
        var defaults = json.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString());

        var stored = await Factory.QueryAsync(db =>
            db.AppSettingDefaults.ToDictionaryAsync(d => d.Key, d => (string?)d.Value));
        defaults.Should().BeEquivalentTo(stored);
        defaults.Should().Contain("GEMINI_MODEL", "gemini-2.5-pro");
        defaults.Should().Contain("RECOMMENDATION_MAX_TRACKS", "20");
        defaults.Should().NotContainKey("GEMINI_API_KEY");
        defaults.Should().Contain("DEEZER_BASE_URL", "https://api.deezer.com/search/album");
        defaults.Keys.Should().NotContain(key => key.StartsWith("LASTFM", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Put_UpsertsValuesVerbatim_DeletesBlankValues_Returns204()
    {
        const string avoided = "Artist One\nArtist Two  \n";
        var response = await PutJsonAsync("/api/settings", new
        {
            settings = new Dictionary<string, string?>
            {
                ["AVOIDED_ARTISTS"] = avoided,           // insert, multi-line, kept verbatim
                ["GEMINI_MODEL"] = "gemini-test-model",  // update an existing row
                ["OLLAMA_SHOUT_MODEL"] = "   ",          // whitespace → delete
                ["OLLAMA_WHISPER_MODEL"] = "",           // empty → delete
                ["DEEZER_BASE_URL"] = null,              // null → delete
                ["NOT_STORED_YET"] = null,               // delete of a missing key is a no-op
            },
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();

        var settings = await GetSettingsAsync();
        settings.Should().Contain("AVOIDED_ARTISTS", avoided);
        settings.Should().Contain("GEMINI_MODEL", "gemini-test-model");
        settings.Should().NotContainKeys("OLLAMA_SHOUT_MODEL", "OLLAMA_WHISPER_MODEL", "DEEZER_BASE_URL", "NOT_STORED_YET");
        settings.Should().Contain("GEMINI_API_KEY", ReasonicApiFactory.GeminiApiKey);
    }

    [Fact]
    public async Task Put_EmptyDictionary_IsANoOp_Returns204()
    {
        var before = await GetSettingsAsync();

        var response = await PutJsonAsync("/api/settings", new { settings = new Dictionary<string, string?>() });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetSettingsAsync()).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Put_BlankKey_Returns400WithError_AndLeavesStoreUntouched(string blankKey)
    {
        var response = await PutJsonAsync("/api/settings", new
        {
            settings = new Dictionary<string, string?>
            {
                ["GEMINI_MODEL"] = "must-not-be-written",
                [blankKey] = "value",
            },
        });

        await ShouldBeErrorAsync(response, HttpStatusCode.BadRequest);
        (await GetSettingsAsync()).Should().Contain("GEMINI_MODEL", "gemini-2.5-pro");
    }

    // ── Epic #65 FR-3: AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS ──────────────

    private const string AutoSwitchKey = "AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS";

    [Fact]
    public async Task GetDefaults_IncludesAutoSwitchToDiscuss_False()
    {
        var response = await Client.GetAsync("/api/settings/defaults");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await ReadJsonAsync(response);
        json.GetProperty(AutoSwitchKey).GetString().Should().Be("false");
    }

    [Fact]
    public async Task Get_FirstRun_ReturnsAutoSwitchToDiscuss_False()
    {
        (await GetSettingsAsync()).Should().Contain(AutoSwitchKey, "false");
    }

    [Fact]
    public async Task Put_AutoSwitchToDiscussTrue_IsReturnedAndSurvivesReseeding()
    {
        var response = await PutJsonAsync("/api/settings", new
        {
            settings = new Dictionary<string, string?> { [AutoSwitchKey] = "true" },
        });
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetSettingsAsync()).Should().Contain(AutoSwitchKey, "true");

        // Same command Program.cs sends at startup: upserts defaults, inserts only missing settings.
        await using (var scope = Factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ISender>()
                .Send(new SeedApplicationSettingsCommand(new Dictionary<string, string?>()));
        }

        (await GetSettingsAsync()).Should().Contain(AutoSwitchKey, "true");
        var defaults = await ReadJsonAsync(await Client.GetAsync("/api/settings/defaults"));
        defaults.GetProperty(AutoSwitchKey).GetString().Should().Be("false");
    }
}
