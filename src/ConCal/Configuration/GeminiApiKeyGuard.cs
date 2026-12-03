namespace ConCal.Configuration;

/// <summary>
/// Reads <c>GEMINI_API_KEY</c> from the process environment on every call (no caching) and never
/// from <c>appsettings.json</c>: the guard has no configuration dependency by construction.
/// </summary>
public sealed class GeminiApiKeyGuard(IEnvironmentVariableProvider provider) : IGeminiApiKeyGuard
{
    /// <summary>The only environment variable this guard ever reads.</summary>
    public const string EnvironmentVariableName = "GEMINI_API_KEY";

    private readonly IEnvironmentVariableProvider _provider =
        provider ?? throw new ArgumentNullException(nameof(provider));

    /// <inheritdoc />
    public string GetRequiredApiKey()
    {
        var value = _provider.GetEnvironmentVariable(EnvironmentVariableName);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new MissingGeminiApiKeyException();
        }

        return value.Trim();
    }
}
