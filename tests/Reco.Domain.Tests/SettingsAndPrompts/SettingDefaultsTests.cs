using Reco.Domain.SettingsAndPrompts;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts):
//   public static class SettingDefaults
//   {
//       // Pure seam so both branches are testable on any OS (100% branch gate):
//       // isWindows ? @"C:\Program Files (x86)\Clementine\clementine.exe" : "clementine"
//       public static string ClementineExePathFor(bool isWindows);
//       // == ClementineExePathFor(OperatingSystem.IsWindows())
//       public static string ClementineExePath { get; }
//
//       // The 13 non-secret, non-prompt defaults copied VERBATIM from legacy AppSettingDefaults.All (minus LASTFM_BASE_URL, removed by Epic #83),
//       // plus AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS = "false" (Epic #65 FR-3),
//       // plus DEEZER_BASE_URL = "https://api.deezer.com/search/album" (Epic #83 FR-1),
//       // keyed by AppSettingKeys, StringComparer.OrdinalIgnoreCase. No secret keys, no prompt keys.
//       public static IReadOnlyDictionary<string, string> All { get; }
//   }
public class SettingDefaultsTests
{
    private static string ExpectedExePath =>
        OperatingSystem.IsWindows() ? @"C:\Program Files (x86)\Clementine\clementine.exe" : "clementine";

    [Fact]
    public void All_ContainsLegacyNonSecretDefaults()
    {
        SettingDefaults.All.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["GEMINI_MODEL"] = "gemini-2.5-pro",
            ["GEMINI_BASE_URL"] = "https://generativelanguage.googleapis.com",
            ["OLLAMA_BASE_URL"] = "http://localhost:11434",
            ["OLLAMA_WHISPER_MODEL"] = "llama3.1:8b",
            ["OLLAMA_SHOUT_MODEL"] = "gemma4:e4b",
            ["CLEMENTINE_EXE_PATH"] = ExpectedExePath,
            ["CLEMENTINE_MATCH_THRESHOLD"] = "0.75",
            ["RECOMMENDATION_MIN_TRACKS"] = "10",
            ["RECOMMENDATION_MAX_TRACKS"] = "20",
            ["RECOMMENDATION_SUGGESTION_CACHE_MINUTES"] = "60",
            ["RECOMMENDATION_HISTORY_MAX_ROWS"] = "10000",
            ["SESSION_MEMORY_SIZE"] = "25",
            ["SESSION_DEFAULT_TRACK_DURATION_SECONDS"] = "210",
            ["AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS"] = "false",
            ["DEEZER_BASE_URL"] = "https://api.deezer.com/search/album",
        });
    }

    [Fact]
    public void All_HasFifteenEntries()
    {
        SettingDefaults.All.Should().HaveCount(15);
    }

    [Fact]
    public void All_ContainsNoLastFmKeys()
    {
        SettingDefaults.All.Should().NotContainKey("LASTFM_BASE_URL");
        SettingDefaults.All.Keys.Should().NotContain(k => k.StartsWith("LASTFM", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void DeezerBaseUrl_DefaultsToDeezerAlbumSearchEndpoint()
    {
        SettingDefaults.All[AppSettingKeys.DeezerBaseUrl].Should().Be("https://api.deezer.com/search/album");
    }

    [Fact]
    public void DeezerBaseUrl_LookupIsCaseInsensitive()
    {
        SettingDefaults.All["deezer_base_url"].Should().Be("https://api.deezer.com/search/album");
    }

    [Fact]
    public void AutoSwitchToDiscussAfterRecommendations_DefaultsToFalse()
    {
        SettingDefaults.All[AppSettingKeys.AutoSwitchToDiscussAfterRecommendations].Should().Be("false");
    }

    [Fact]
    public void ClementineExePath_DependsOnOperatingSystem()
    {
        SettingDefaults.ClementineExePath.Should().Be(ExpectedExePath);
        SettingDefaults.All[AppSettingKeys.ClementineExePath].Should().Be(ExpectedExePath);
    }

    [Theory]
    [InlineData(true, @"C:\Program Files (x86)\Clementine\clementine.exe")]
    [InlineData(false, "clementine")]
    public void ClementineExePathFor_ReturnsPlatformPath(bool isWindows, string expected)
    {
        SettingDefaults.ClementineExePathFor(isWindows).Should().Be(expected);
    }

    [Fact]
    public void All_LookupIsCaseInsensitive()
    {
        SettingDefaults.All["gemini_model"].Should().Be("gemini-2.5-pro");
        SettingDefaults.All.ContainsKey("Session_Memory_Size").Should().BeTrue();
    }

    [Fact]
    public void All_ContainsNoSecretKeys()
    {
        SettingDefaults.All.Keys.Should().OnlyContain(k => !SettingKey.Create(k).IsSecret);
    }

    [Fact]
    public void All_ContainsNoPromptKeys()
    {
        SettingDefaults.All.Keys.Should().NotIntersectWith(PromptDefaults.All.Keys);
    }
}
