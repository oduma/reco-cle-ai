using System.Text;
using Reco.Domain.Recommendations;

namespace Reco.Application.Recommendations;

/// <summary>
/// Pure text formatting of the enriched recommendation prompt (Epic #3 FR-1.4). Every block ends with a
/// blank line (<c>"\n\n"</c>) so blocks concatenate directly; an absent block is the empty string.
/// </summary>
internal static class RecommendationPromptBuilder
{
    private const string NoRepeatHeader =
        "You have already recommended the following tracks recently — do not suggest them again:";

    private const string ActiveRecommendationsHeader =
        "The user currently has the following recommended tracks displayed on screen:";

    private const string AvoidArtistsHeader =
        "The following artists are on the user's permanent avoid list — do not recommend any track by these artists under any circumstances:";

    /// <summary>The Phase 17 "do not suggest again" block, or empty when there is no history.</summary>
    public static string NoRepeatBlock(IReadOnlyList<RecommendationHistoryEntry> history) =>
        Block(NoRepeatHeader, history.Select(e => $"{e.Track.Artist} — {e.Track.Title}").ToList());

    /// <summary>The Phase 20 permanent avoid-list block, or empty when no artist is avoided.</summary>
    public static string AvoidArtistsBlock(IReadOnlyList<AvoidedArtist> artists) =>
        Block(AvoidArtistsHeader, artists.Select(a => a.Name).ToList());

    /// <summary>
    /// The Epic #65 Discuss-mode block listing the displayed tracks (<c>Artist — Title (Album)</c>, the
    /// album omitted when unknown), or empty when nothing is displayed.
    /// </summary>
    public static string ActiveRecommendationsBlock(IReadOnlyList<TrackIdentity> tracks) =>
        Block(
            ActiveRecommendationsHeader,
            tracks.Select(t => t.Album is null ? $"{t.Artist} — {t.Title}" : $"{t.Artist} — {t.Title} ({t.Album})").ToList());

    /// <summary>The Phase 13 mood line, or empty for a blank annotation.</summary>
    public static string MoodLine(string? annotation) =>
        string.IsNullOrWhiteSpace(annotation) ? string.Empty : $"{annotation}\n\n";

    /// <summary>The Phase 16 environment line: the trimmed non-blank parts joined by a space, or empty.</summary>
    public static string EnvironmentLine(string? location, string? weather)
    {
        List<string> parts = new(2);
        if (!string.IsNullOrWhiteSpace(location))
        {
            parts.Add(location.Trim());
        }

        if (!string.IsNullOrWhiteSpace(weather))
        {
            parts.Add(weather.Trim());
        }

        return parts.Count > 0 ? string.Join(" ", parts) + "\n\n" : string.Empty;
    }

    /// <summary>
    /// Assembles the final prompt, prefixing the session preamble when there is one. Recommend mode passes
    /// an empty active-recommendations block; Discuss mode passes empty no-repeat and avoid blocks.
    /// </summary>
    public static string Compose(
        string? preamble,
        string environmentLine,
        string activeRecommendationsBlock,
        string noRepeatBlock,
        string avoidArtistsBlock,
        string moodLine,
        string prompt)
    {
        var blocks = $"{environmentLine}{activeRecommendationsBlock}{noRepeatBlock}{avoidArtistsBlock}{moodLine}";
        return preamble is not null ? $"{preamble}\n\n{blocks}My question: {prompt}" : $"{blocks}{prompt}";
    }

    private static string Block(string header, IReadOnlyList<string> lines)
    {
        if (lines.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(header).Append('\n');
        foreach (var line in lines)
        {
            sb.Append("- ").Append(line).Append('\n');
        }

        return sb.Append('\n').ToString();
    }
}
