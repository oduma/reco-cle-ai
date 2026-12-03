namespace ConCal.Domain;

/// <summary>Decides whether an album-artist credit is a "Various Artists" placeholder.</summary>
public static class VariousArtistsFilter
{
    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="albumArtist"/> is blank or, once trimmed,
    /// equals (ordinal, case-insensitive) any trimmed non-blank entry of <paramref name="ignoreList"/>.
    /// </summary>
    public static bool ShouldIgnore(string? albumArtist, IEnumerable<string> ignoreList)
    {
        ArgumentNullException.ThrowIfNull(ignoreList);

        if (string.IsNullOrWhiteSpace(albumArtist))
        {
            return true;
        }

        var candidate = albumArtist.Trim();
        foreach (var entry in ignoreList)
        {
            if (!string.IsNullOrWhiteSpace(entry)
                && string.Equals(candidate, entry.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
