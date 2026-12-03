namespace ConCal.Configuration;

/// <summary>Startup guard that yields the Gemini API key from the process environment only.</summary>
public interface IGeminiApiKeyGuard
{
    /// <summary>Returns the trimmed Gemini API key.</summary>
    /// <exception cref="MissingGeminiApiKeyException">The key is not set, empty, or whitespace.</exception>
    string GetRequiredApiKey();
}
