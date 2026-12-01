using System.Text.RegularExpressions;

namespace Reco.Domain.Recommendations;

/// <summary>
/// Fuzzy matching rules used to decide whether a suggested track is the same as a library track.
/// </summary>
public static class TrackMatchingPolicy
{
    private static readonly Regex NonWordChars = new(@"[^\w\s]", RegexOptions.Compiled);
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    /// <summary>
    /// Lowercases the value, replaces punctuation with spaces and collapses whitespace.
    /// Null or whitespace input yields an empty string.
    /// </summary>
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = NonWordChars.Replace(value.ToLowerInvariant(), " ");
        return Whitespace.Replace(normalized, " ").Trim();
    }

    /// <summary>
    /// Scores two already-normalized strings: exact match 1.0, substring 0.9,
    /// otherwise Jaccard overlap of their distinct space-separated tokens.
    /// </summary>
    public static SimilarityScore ComputeSimilarity(string normalizedA, string normalizedB)
    {
        ArgumentNullException.ThrowIfNull(normalizedA);
        ArgumentNullException.ThrowIfNull(normalizedB);

        if (normalizedA.Length == 0 || normalizedB.Length == 0)
        {
            return normalizedA.Length == normalizedB.Length ? SimilarityScore.Full : SimilarityScore.Zero;
        }

        if (normalizedA == normalizedB)
        {
            return SimilarityScore.Full;
        }

        if (normalizedA.Contains(normalizedB, StringComparison.Ordinal)
            || normalizedB.Contains(normalizedA, StringComparison.Ordinal))
        {
            return SimilarityScore.From(0.9);
        }

        HashSet<string> tokensA = [.. normalizedA.Split(' ', StringSplitOptions.RemoveEmptyEntries)];
        HashSet<string> tokensB = [.. normalizedB.Split(' ', StringSplitOptions.RemoveEmptyEntries)];
        var intersection = tokensA.Count(tokensB.Contains);
        var union = tokensA.Count + tokensB.Count - intersection;
        return SimilarityScore.From((double)intersection / union);
    }

    /// <summary>
    /// Returns whether both the artist and the title similarity meet the threshold. Album is ignored.
    /// </summary>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public static bool IsMatch(TrackIdentity suggested, TrackIdentity candidate, SimilarityScore threshold)
    {
        ArgumentNullException.ThrowIfNull(suggested);
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(threshold);

        return ComputeSimilarity(suggested.NormalizedArtist, candidate.NormalizedArtist).MeetsThreshold(threshold)
            && ComputeSimilarity(suggested.NormalizedTitle, candidate.NormalizedTitle).MeetsThreshold(threshold);
    }
}
