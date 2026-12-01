namespace Reco.Domain.Recommendations;

/// <summary>
/// Parses the user's avoided-artists list and removes matching suggestions.
/// </summary>
public static class AvoidedArtistsFilter
{
    private static readonly char[] LineSeparators = ['\r', '\n'];

    /// <summary>
    /// Parses one artist per line: trims, drops blank lines and removes case-insensitive
    /// duplicates, keeping the first occurrence in order.
    /// </summary>
    public static IReadOnlyList<AvoidedArtist> Parse(string? raw)
    {
        var lines = (raw ?? string.Empty).Split(
            LineSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        List<AvoidedArtist> artists = [];
        foreach (var line in lines)
        {
            var artist = AvoidedArtist.Create(line);
            if (!artists.Contains(artist))
            {
                artists.Add(artist);
            }
        }

        return artists;
    }

    /// <summary>
    /// Returns the items whose artist matches no avoided artist, preserving order.
    /// Items with a null artist are kept.
    /// </summary>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public static IReadOnlyList<T> Filter<T>(
        IEnumerable<T> items, Func<T, string?> artistSelector, IReadOnlyCollection<AvoidedArtist> avoided)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(artistSelector);
        ArgumentNullException.ThrowIfNull(avoided);

        List<T> kept = [];
        foreach (var item in items)
        {
            var artist = artistSelector(item);
            if (!avoided.Any(a => a.Matches(artist)))
            {
                kept.Add(item);
            }
        }

        return kept;
    }
}
