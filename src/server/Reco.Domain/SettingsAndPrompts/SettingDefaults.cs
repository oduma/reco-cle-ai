namespace Reco.Domain.SettingsAndPrompts;

/// <summary>
/// Default values for every non-secret, non-prompt application setting.
/// </summary>
public static class SettingDefaults
{
    /// <summary>Gets the Clementine executable path for the current operating system.</summary>
    public static string ClementineExePath => ClementineExePathFor(OperatingSystem.IsWindows());

    /// <summary>Gets the defaults keyed by <see cref="AppSettingKeys"/> (case-insensitive).</summary>
    public static IReadOnlyDictionary<string, string> All { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [AppSettingKeys.GeminiModel] = "gemini-2.5-pro",
            [AppSettingKeys.GeminiBaseUrl] = "https://generativelanguage.googleapis.com",
            [AppSettingKeys.OllamaBaseUrl] = "http://localhost:11434",
            [AppSettingKeys.OllamaWhisperModel] = "llama3.1:8b",
            [AppSettingKeys.OllamaShoutModel] = "gemma4:e4b",
            [AppSettingKeys.LastFmBaseUrl] = "https://ws.audioscrobbler.com/2.0/",
            [AppSettingKeys.DeezerBaseUrl] = "https://api.deezer.com/search/album",
            [AppSettingKeys.ClementineExePath] = ClementineExePath,
            [AppSettingKeys.ClementineMatchThreshold] = "0.75",
            [AppSettingKeys.RecommendationMinTracks] = "10",
            [AppSettingKeys.RecommendationMaxTracks] = "20",
            [AppSettingKeys.RecommendationSuggestionCacheMinutes] = "60",
            [AppSettingKeys.RecommendationHistoryMaxRows] = "10000",
            [AppSettingKeys.SessionMemorySize] = "25",
            [AppSettingKeys.SessionDefaultTrackDurationSeconds] = "210",
            [AppSettingKeys.AutoSwitchToDiscussAfterRecommendations] = "false",
        };

    /// <summary>
    /// Returns the default Clementine executable path for Windows or for other platforms.
    /// </summary>
    public static string ClementineExePathFor(bool isWindows) =>
        isWindows ? @"C:\Program Files (x86)\Clementine\clementine.exe" : "clementine";
}
