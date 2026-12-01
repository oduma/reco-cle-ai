namespace Reco.Api.Hosting;

/// <summary>
/// Produces log-safe text for a secret (e.g. <c>GEMINI_API_KEY</c>) in startup diagnostics
/// (Epic #2 FR-5.4). The full secret is never returned, and no substring of a short secret is
/// ever returned either.
/// </summary>
public static class SecretLogFormatter
{
    /// <summary>The minimum secret length for which a prefix may be logged.</summary>
    public const int MinLengthForPrefix = 8;

    /// <summary>The number of leading characters logged for a sufficiently long secret.</summary>
    public const int PrefixLength = 4;

    /// <summary>
    /// Returns <c>"NOT SET"</c> for a missing/blank secret, <c>"set"</c> for a secret shorter than
    /// <see cref="MinLengthForPrefix"/>, otherwise its first <see cref="PrefixLength"/> characters followed by an ellipsis.
    /// </summary>
    public static string Describe(string? secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            return "NOT SET";
        }

        return secret.Length < MinLengthForPrefix ? "set" : $"{secret[..PrefixLength]}…";
    }
}
