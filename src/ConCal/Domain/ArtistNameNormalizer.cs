using System.Globalization;
using System.Text;
using ConCal.Configuration;

namespace ConCal.Domain;

/// <summary>
/// Pass 2 artist-name normalizer (Epic FR-8): surface cleanup, a canonical comparison key,
/// equivalence grouping and deterministic canonical display selection. Pure and stateless.
/// </summary>
public static class ArtistNameNormalizer
{
    private const string LeadingThe = "the ";

    /// <summary>
    /// Composes to FormC, maps typographic quotes/dashes to ASCII, collapses every whitespace run
    /// into a single space and trims the ends.
    /// </summary>
    public static string CleanDisplayName(string raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        var composed = raw.Normalize(NormalizationForm.FormC);
        var builder = new StringBuilder(composed.Length);
        foreach (var c in composed)
        {
            builder.Append(MapTypography(c));
        }

        return CollapseWhitespace(builder.ToString());
    }

    /// <summary>
    /// Builds the equivalence key: cleaned, lower-cased (invariant), diacritics removed, optionally
    /// without a leading "the ", apostrophes and dots removed, other punctuation turned into spaces,
    /// whitespace collapsed. Punctuation-only names fall back to the cleaned, lower-cased name.
    /// </summary>
    public static string BuildComparisonKey(string rawOrCleaned, bool stripLeadingThe)
    {
        ArgumentNullException.ThrowIfNull(rawOrCleaned);

        var cleaned = CleanDisplayName(rawOrCleaned);
        var lowered = RemoveDiacritics(cleaned.ToLowerInvariant());

        if (stripLeadingThe && lowered.StartsWith(LeadingThe, StringComparison.Ordinal) && lowered.Length > LeadingThe.Length)
        {
            lowered = lowered[LeadingThe.Length..];
        }

        var builder = new StringBuilder(lowered.Length);
        foreach (var c in lowered)
        {
            if (c is '\'' or '.')
            {
                continue;
            }

            builder.Append(char.IsPunctuation(c) ? ' ' : c);
        }

        var key = CollapseWhitespace(builder.ToString());
        return key.Length > 0 ? key : cleaned.ToLowerInvariant();
    }

    /// <summary>
    /// Groups raw artist names by comparison key and picks one canonical display name per group:
    /// summed weight desc, diacritic-bearing char count desc, casing score desc, then ordinal asc.
    /// </summary>
    public static ArtistNormalizationResult Normalize(
        IReadOnlyDictionary<string, int> artistFrequencies,
        NormalizationOptions options)
    {
        ArgumentNullException.ThrowIfNull(artistFrequencies);
        ArgumentNullException.ThrowIfNull(options);

        foreach (var (raw, count) in artistFrequencies)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count, raw);
        }

        // key -> (cleaned candidate -> summed weight)
        var groups = new Dictionary<string, Dictionary<string, long>>(StringComparer.Ordinal);
        var rawKeys = new List<(string Raw, string Key)>(artistFrequencies.Count);
        foreach (var (raw, count) in artistFrequencies)
        {
            var key = BuildComparisonKey(raw, options.StripLeadingTheForMatching);
            rawKeys.Add((raw, key));

            if (!groups.TryGetValue(key, out var candidates))
            {
                candidates = new Dictionary<string, long>(StringComparer.Ordinal);
                groups.Add(key, candidates);
            }

            var cleaned = CleanDisplayName(raw);
            candidates[cleaned] = candidates.GetValueOrDefault(cleaned) + count;
        }

        var canonicalByKey = new Dictionary<string, string>(groups.Count, StringComparer.Ordinal);
        foreach (var (key, candidates) in groups)
        {
            canonicalByKey.Add(key, SelectCanonical(candidates));
        }

        var renameMap = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (raw, key) in rawKeys)
        {
            var canonical = canonicalByKey[key];
            if (!string.Equals(raw, canonical, StringComparison.Ordinal))
            {
                renameMap.Add(raw, canonical);
            }
        }

        var before = artistFrequencies.Count;
        var after = groups.Count;
        return new ArtistNormalizationResult(renameMap, before, before - after, after, renameMap.Count);
    }

    private static string SelectCanonical(Dictionary<string, long> candidates)
    {
        Candidate? best = null;
        foreach (var (display, weight) in candidates)
        {
            var candidate = new Candidate(display, weight, CountDiacriticChars(display), CasingScore(display));
            if (best is null || candidate.Outranks(best))
            {
                best = candidate;
            }
        }

        return best!.Display;
    }

    private static char MapTypography(char c) => c switch
    {
        '’' or '‘' or '‛' or '′' => '\'',
        '“' or '”' => '"',
        '–' or '—' => '-',
        _ => c,
    };

    /// <summary>Collapses every <see cref="char.IsWhiteSpace(char)"/> run into one space and trims.</summary>
    private static string CollapseWhitespace(string value)
    {
        var builder = new StringBuilder(value.Length);
        var pendingSpace = false;
        foreach (var c in value)
        {
            if (char.IsWhiteSpace(c))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(c);
        }

        return builder.ToString();
    }

    private static string RemoveDiacritics(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (!IsNonSpacingMark(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Counts diacritic-bearing characters (not marks): in the FormD decomposition, every base
    /// character followed by one or more non-spacing marks counts once.
    /// </summary>
    private static int CountDiacriticChars(string candidate)
    {
        var count = 0;
        var baseAlreadyCounted = true; // a leading orphan mark has no base char to count
        foreach (var c in candidate.Normalize(NormalizationForm.FormD))
        {
            if (!IsNonSpacingMark(c))
            {
                baseAlreadyCounted = false;
            }
            else if (!baseAlreadyCounted)
            {
                count++;
                baseAlreadyCounted = true;
            }
        }

        return count;
    }

    /// <summary>2 when both upper- and lower-case letters occur, 1 when letters are all upper, else 0.</summary>
    private static int CasingScore(string candidate)
    {
        var hasUpper = false;
        var hasLower = false;
        foreach (var c in candidate)
        {
            hasUpper |= char.IsUpper(c);
            hasLower |= char.IsLower(c);
        }

        return hasUpper ? (hasLower ? 2 : 1) : 0;
    }

    private static bool IsNonSpacingMark(char c) =>
        CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark;

    private sealed record Candidate(string Display, long Weight, int Diacritics, int Casing)
    {
        public bool Outranks(Candidate other)
        {
            if (Weight != other.Weight)
            {
                return Weight > other.Weight;
            }

            if (Diacritics != other.Diacritics)
            {
                return Diacritics > other.Diacritics;
            }

            if (Casing != other.Casing)
            {
                return Casing > other.Casing;
            }

            return string.CompareOrdinal(Display, other.Display) < 0;
        }
    }
}
