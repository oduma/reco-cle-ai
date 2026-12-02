namespace Reco.Domain.SettingsAndPrompts;

/// <summary>
/// The keys stored in the app_settings table.
/// </summary>
public static class AppSettingKeys
{
    // ── Non-secret, non-prompt settings ───────────────────────────────────────

    /// <summary>Gemini model name.</summary>
    public const string GeminiModel = "GEMINI_MODEL";

    /// <summary>Gemini API base URL.</summary>
    public const string GeminiBaseUrl = "GEMINI_BASE_URL";

    /// <summary>Ollama API base URL.</summary>
    public const string OllamaBaseUrl = "OLLAMA_BASE_URL";

    /// <summary>Ollama model used by Inner Whisper.</summary>
    public const string OllamaWhisperModel = "OLLAMA_WHISPER_MODEL";

    /// <summary>Ollama model used by Inner Shout.</summary>
    public const string OllamaShoutModel = "OLLAMA_SHOUT_MODEL";

    /// <summary>Last.fm API base URL.</summary>
    public const string LastFmBaseUrl = "LASTFM_BASE_URL";

    /// <summary>Deezer album-search API base URL used for album art.</summary>
    public const string DeezerBaseUrl = "DEEZER_BASE_URL";

    /// <summary>Clementine executable path.</summary>
    public const string ClementineExePath = "CLEMENTINE_EXE_PATH";

    /// <summary>Library match similarity threshold.</summary>
    public const string ClementineMatchThreshold = "CLEMENTINE_MATCH_THRESHOLD";

    /// <summary>Minimum recommended tracks.</summary>
    public const string RecommendationMinTracks = "RECOMMENDATION_MIN_TRACKS";

    /// <summary>Maximum recommended tracks.</summary>
    public const string RecommendationMaxTracks = "RECOMMENDATION_MAX_TRACKS";

    /// <summary>Suggestion cache lifetime in minutes.</summary>
    public const string RecommendationSuggestionCacheMinutes = "RECOMMENDATION_SUGGESTION_CACHE_MINUTES";

    /// <summary>Recommendation history row cap.</summary>
    public const string RecommendationHistoryMaxRows = "RECOMMENDATION_HISTORY_MAX_ROWS";

    /// <summary>Session memory capacity in AI replies.</summary>
    public const string SessionMemorySize = "SESSION_MEMORY_SIZE";

    /// <summary>Assumed track duration when unknown.</summary>
    public const string SessionDefaultTrackDurationSeconds = "SESSION_DEFAULT_TRACK_DURATION_SECONDS";

    /// <summary>Whether the chat switches to Discuss mode after a successful recommendation.</summary>
    public const string AutoSwitchToDiscussAfterRecommendations = "AUTO_SWITCH_TO_DISCUSS_AFTER_RECOMMENDATIONS";

    // ── Prompt settings ───────────────────────────────────────────────────────

    /// <summary>Legacy global recommendation instruction.</summary>
    public const string RecommendationInstruction = "RECOMMENDATION_INSTRUCTION";

    /// <summary>Musical Diary system instruction.</summary>
    public const string DiarySystemInstruction = "DIARY_SYSTEM_INSTRUCTION";

    /// <summary>Legacy session memory instruction.</summary>
    public const string SessionMemoryInstruction = "SESSION_MEMORY_INSTRUCTION";

    /// <summary>Poetic mood annotation.</summary>
    public const string MoodAnnotationPoetic = "MOOD_ANNOTATION_POETIC";

    /// <summary>Humorous mood annotation.</summary>
    public const string MoodAnnotationHumorous = "MOOD_ANNOTATION_HUMOROUS";

    /// <summary>Cosmic mood annotation.</summary>
    public const string MoodAnnotationCosmic = "MOOD_ANNOTATION_COSMIC";

    /// <summary>Minimalist mood annotation.</summary>
    public const string MoodAnnotationMinimalist = "MOOD_ANNOTATION_MINIMALIST";

    /// <summary>Romantic mood annotation.</summary>
    public const string MoodAnnotationRomantic = "MOOD_ANNOTATION_ROMANTIC";

    /// <summary>Chaotic mood annotation.</summary>
    public const string MoodAnnotationChaotic = "MOOD_ANNOTATION_CHAOTIC";

    /// <summary>Noir mood annotation.</summary>
    public const string MoodAnnotationNoir = "MOOD_ANNOTATION_NOIR";

    /// <summary>Psychedelic mood annotation.</summary>
    public const string MoodAnnotationPsychedelic = "MOOD_ANNOTATION_PSYCHEDELIC";

    // ── Other stored settings ─────────────────────────────────────────────────

    /// <summary>Name of the active prompt set.</summary>
    public const string ActivePromptSetName = "ACTIVE_PROMPT_SET_NAME";

    /// <summary>Newline-delimited list of artists never to recommend.</summary>
    public const string AvoidedArtists = "AVOIDED_ARTISTS";

    /// <summary>Whether to add the user's location to prompts.</summary>
    public const string UseUserLocation = "USE_USER_LOCATION";

    /// <summary>Whether to add the current weather to prompts.</summary>
    public const string UseCurrentWeather = "USE_CURRENT_WEATHER";

    /// <summary>Path to the Clementine library database.</summary>
    public const string ClementineDbPath = "CLEMENTINE_DB_PATH";

    /// <summary>Gemini API key (secret).</summary>
    public const string GeminiApiKey = "GEMINI_API_KEY";

    /// <summary>Last.fm API key (secret).</summary>
    public const string LastFmApiKey = "LASTFM_API_KEY";
}
