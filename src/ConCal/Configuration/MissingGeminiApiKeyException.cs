namespace ConCal.Configuration;

/// <summary>
/// Thrown when <c>GEMINI_API_KEY</c> is not set or is blank. The message is a fixed, actionable
/// constant; the type deliberately offers no way to attach the key value (no string ctor, no extra state).
/// </summary>
public sealed class MissingGeminiApiKeyException : InvalidOperationException
{
    private const string ActionableMessage =
        "The GEMINI_API_KEY environment variable is not set or is empty. Set GEMINI_API_KEY in the environment (it is never read from appsettings.json) and run ConCal again.";

    /// <summary>Creates the exception with the fixed actionable message.</summary>
    public MissingGeminiApiKeyException()
        : base(ActionableMessage)
    {
    }
}
