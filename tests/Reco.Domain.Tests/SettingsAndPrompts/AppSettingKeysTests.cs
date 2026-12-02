using Reco.Domain.Recommendations;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Domain.Tests.SettingsAndPrompts;

// Contract (Reco.Domain.SettingsAndPrompts):
//   public static class AppSettingKeys
//   {
//       // Non-secret, non-prompt settings (legacy AppSettingDefaults.*Key)
//       public const string GeminiModel                          = "GEMINI_MODEL";
//       public const string GeminiBaseUrl                        = "GEMINI_BASE_URL";
//       public const string OllamaBaseUrl                        = "OLLAMA_BASE_URL";
//       public const string OllamaWhisperModel                   = "OLLAMA_WHISPER_MODEL";
//       public const string OllamaShoutModel                     = "OLLAMA_SHOUT_MODEL";
//       public const string ClementineExePath                    = "CLEMENTINE_EXE_PATH";
//       public const string ClementineMatchThreshold             = "CLEMENTINE_MATCH_THRESHOLD";
//       public const string RecommendationMinTracks              = "RECOMMENDATION_MIN_TRACKS";
//       public const string RecommendationMaxTracks              = "RECOMMENDATION_MAX_TRACKS";
//       public const string RecommendationSuggestionCacheMinutes = "RECOMMENDATION_SUGGESTION_CACHE_MINUTES";
//       public const string RecommendationHistoryMaxRows         = "RECOMMENDATION_HISTORY_MAX_ROWS";
//       public const string SessionMemorySize                    = "SESSION_MEMORY_SIZE";
//       public const string SessionDefaultTrackDurationSeconds   = "SESSION_DEFAULT_TRACK_DURATION_SECONDS";
//       public const string AutoSwitchToDiscussAfterRecommendations = "AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS"; // Epic #65 FR-3
//       public const string DeezerBaseUrl                        = "DEEZER_BASE_URL";  // Epic #83 FR-1
//       // Prompt keys (legacy AiPromptDefaults.*Key)
//       public const string RecommendationInstruction            = "RECOMMENDATION_INSTRUCTION";
//       public const string DiarySystemInstruction               = "DIARY_SYSTEM_INSTRUCTION";
//       public const string SessionMemoryInstruction             = "SESSION_MEMORY_INSTRUCTION";
//       public const string MoodAnnotationPoetic                 = "MOOD_ANNOTATION_POETIC";
//       public const string MoodAnnotationHumorous               = "MOOD_ANNOTATION_HUMOROUS";
//       public const string MoodAnnotationCosmic                 = "MOOD_ANNOTATION_COSMIC";
//       public const string MoodAnnotationMinimalist             = "MOOD_ANNOTATION_MINIMALIST";
//       public const string MoodAnnotationRomantic               = "MOOD_ANNOTATION_ROMANTIC";
//       public const string MoodAnnotationChaotic                = "MOOD_ANNOTATION_CHAOTIC";
//       public const string MoodAnnotationNoir                   = "MOOD_ANNOTATION_NOIR";
//       public const string MoodAnnotationPsychedelic            = "MOOD_ANNOTATION_PSYCHEDELIC";
//       // Other keys stored in app_settings (legacy string literals)
//       public const string ActivePromptSetName                  = "ACTIVE_PROMPT_SET_NAME";
//       public const string AvoidedArtists                       = "AVOIDED_ARTISTS";
//       public const string UseUserLocation                      = "USE_USER_LOCATION";
//       public const string UseCurrentWeather                    = "USE_CURRENT_WEATHER";
//       public const string ClementineDbPath                     = "CLEMENTINE_DB_PATH";
//       public const string GeminiApiKey                         = "GEMINI_API_KEY";   // secret
//       // The LASTFM_API_KEY / LASTFM_BASE_URL constants were removed by Epic #83 FR-1 (Deezer replaces Last.fm).
//   }
public class AppSettingKeysTests
{
    [Theory]
    [InlineData(AppSettingKeys.GeminiModel, "GEMINI_MODEL")]
    [InlineData(AppSettingKeys.GeminiBaseUrl, "GEMINI_BASE_URL")]
    [InlineData(AppSettingKeys.OllamaBaseUrl, "OLLAMA_BASE_URL")]
    [InlineData(AppSettingKeys.OllamaWhisperModel, "OLLAMA_WHISPER_MODEL")]
    [InlineData(AppSettingKeys.OllamaShoutModel, "OLLAMA_SHOUT_MODEL")]
    [InlineData(AppSettingKeys.ClementineExePath, "CLEMENTINE_EXE_PATH")]
    [InlineData(AppSettingKeys.ClementineMatchThreshold, "CLEMENTINE_MATCH_THRESHOLD")]
    [InlineData(AppSettingKeys.RecommendationMinTracks, "RECOMMENDATION_MIN_TRACKS")]
    [InlineData(AppSettingKeys.RecommendationMaxTracks, "RECOMMENDATION_MAX_TRACKS")]
    [InlineData(AppSettingKeys.RecommendationSuggestionCacheMinutes, "RECOMMENDATION_SUGGESTION_CACHE_MINUTES")]
    [InlineData(AppSettingKeys.RecommendationHistoryMaxRows, "RECOMMENDATION_HISTORY_MAX_ROWS")]
    [InlineData(AppSettingKeys.SessionMemorySize, "SESSION_MEMORY_SIZE")]
    [InlineData(AppSettingKeys.SessionDefaultTrackDurationSeconds, "SESSION_DEFAULT_TRACK_DURATION_SECONDS")]
    [InlineData(AppSettingKeys.AutoSwitchToDiscussAfterRecommendations, "AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS")]
    [InlineData(AppSettingKeys.DeezerBaseUrl, "DEEZER_BASE_URL")]
    [InlineData(AppSettingKeys.RecommendationInstruction, "RECOMMENDATION_INSTRUCTION")]
    [InlineData(AppSettingKeys.DiarySystemInstruction, "DIARY_SYSTEM_INSTRUCTION")]
    [InlineData(AppSettingKeys.SessionMemoryInstruction, "SESSION_MEMORY_INSTRUCTION")]
    [InlineData(AppSettingKeys.MoodAnnotationPoetic, "MOOD_ANNOTATION_POETIC")]
    [InlineData(AppSettingKeys.MoodAnnotationHumorous, "MOOD_ANNOTATION_HUMOROUS")]
    [InlineData(AppSettingKeys.MoodAnnotationCosmic, "MOOD_ANNOTATION_COSMIC")]
    [InlineData(AppSettingKeys.MoodAnnotationMinimalist, "MOOD_ANNOTATION_MINIMALIST")]
    [InlineData(AppSettingKeys.MoodAnnotationRomantic, "MOOD_ANNOTATION_ROMANTIC")]
    [InlineData(AppSettingKeys.MoodAnnotationChaotic, "MOOD_ANNOTATION_CHAOTIC")]
    [InlineData(AppSettingKeys.MoodAnnotationNoir, "MOOD_ANNOTATION_NOIR")]
    [InlineData(AppSettingKeys.MoodAnnotationPsychedelic, "MOOD_ANNOTATION_PSYCHEDELIC")]
    [InlineData(AppSettingKeys.ActivePromptSetName, "ACTIVE_PROMPT_SET_NAME")]
    [InlineData(AppSettingKeys.AvoidedArtists, "AVOIDED_ARTISTS")]
    [InlineData(AppSettingKeys.UseUserLocation, "USE_USER_LOCATION")]
    [InlineData(AppSettingKeys.UseCurrentWeather, "USE_CURRENT_WEATHER")]
    [InlineData(AppSettingKeys.ClementineDbPath, "CLEMENTINE_DB_PATH")]
    [InlineData(AppSettingKeys.GeminiApiKey, "GEMINI_API_KEY")]
    public void Constant_HasLegacyWireValue(string actual, string expected)
    {
        actual.Should().Be(expected);
    }

    [Fact]
    public void GeminiApiKey_IsTheOnlySecretKey()
    {
        SettingKey.Create(AppSettingKeys.GeminiApiKey).IsSecret.Should().BeTrue();
        AllConstants()
            .Where(c => SettingKey.Create(c.Value).IsSecret)
            .Select(c => c.Value)
            .Should().Equal(AppSettingKeys.GeminiApiKey);
    }

    [Fact]
    public void LastFmConstants_AreGone()
    {
        AllConstants().Select(c => c.Name).Should().NotContain(name => name.StartsWith("LastFm", StringComparison.OrdinalIgnoreCase));
        AllConstants().Select(c => c.Value).Should().NotContain(value => value.StartsWith("LASTFM", StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<(string Name, string Value)> AllConstants() =>
        typeof(AppSettingKeys)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (f.Name, (string)f.GetRawConstantValue()!));

    [Fact]
    public void AutoSwitchToDiscussAfterRecommendations_IsNotSecret()
    {
        SettingKey.Create(AppSettingKeys.AutoSwitchToDiscussAfterRecommendations).IsSecret.Should().BeFalse();
    }

    [Fact]
    public void DeezerBaseUrl_IsNotSecret()
    {
        SettingKey.Create(AppSettingKeys.DeezerBaseUrl).IsSecret.Should().BeFalse();
    }

    [Fact]
    public void MoodAnnotationKeys_MatchMoodAnnotationSettingKeys()
    {
        var moodKeys = Mood.All
            .Where(m => !m.IsNormal)
            .Select(m => m.AnnotationSettingKey);

        moodKeys.Should().Equal(
            AppSettingKeys.MoodAnnotationPoetic,
            AppSettingKeys.MoodAnnotationHumorous,
            AppSettingKeys.MoodAnnotationCosmic,
            AppSettingKeys.MoodAnnotationMinimalist,
            AppSettingKeys.MoodAnnotationRomantic,
            AppSettingKeys.MoodAnnotationChaotic,
            AppSettingKeys.MoodAnnotationNoir,
            AppSettingKeys.MoodAnnotationPsychedelic);
    }
}
