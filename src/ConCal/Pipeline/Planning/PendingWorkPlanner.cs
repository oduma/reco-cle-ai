using ConCal.Configuration;
using ConCal.Domain;

namespace ConCal.Pipeline.Planning;

/// <summary>
/// Builds the Pass 1 work plan. <see cref="RequiredCreditKeys"/> and <see cref="RequiredAlbumKey"/> are the
/// single source of truth for which cache keys a song depends on, shared with <see cref="UpstreamDependencyGuard"/>.
/// </summary>
internal static class PendingWorkPlanner
{
    public static IReadOnlyList<ClementineSong> DeduplicateByFilename(IReadOnlyList<ClementineSong> songs)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<ClementineSong>(songs.Count);
        foreach (var song in songs)
        {
            if (seen.Add(song.Filename))
            {
                result.Add(song);
            }
        }

        return result;
    }

    public static PendingWorkPlan Build(
        IReadOnlyList<ClementineSong> librarySongs,
        IReadOnlySet<string> pendingFilenames,
        FilteringOptions filtering)
    {
        var library = DeduplicateByFilename(librarySongs);
        var libraryFilenames = library.Select(s => s.Filename).ToHashSet(StringComparer.Ordinal);
        var pending = library.Where(s => pendingFilenames.Contains(s.Filename)).ToList();
        var orphaned = pendingFilenames.Count(f => !libraryFilenames.Contains(f));

        var creditKeys = new HashSet<string>(StringComparer.Ordinal);
        var albumKeys = new HashSet<string>(StringComparer.Ordinal);
        var credits = new List<CreditWorkItem>();
        var albums = new List<AlbumWorkItem>();

        foreach (var song in pending)
        {
            foreach (var raw in CreditFields(song, filtering))
            {
                var key = CacheKeyNormalizer.Normalize(raw);
                if (key.Length > 0 && creditKeys.Add(key))
                {
                    credits.Add(new CreditWorkItem(key, raw.Trim()));
                }
            }

            if (RequiredAlbumKey(song) is { } albumKey && albumKeys.Add(albumKey))
            {
                albums.Add(new AlbumWorkItem(albumKey, song.Album.Trim()));
            }
        }

        return new PendingWorkPlan(library, pending, orphaned, credits, albums);
    }

    /// <summary>
    /// The normalised, non-empty, distinct credit keys a song depends on: artist, album artist (unless it is an
    /// ignored "Various Artists" placeholder) and composer, in that order.
    /// </summary>
    public static IReadOnlyList<string> RequiredCreditKeys(ClementineSong song, FilteringOptions filtering)
        => CreditFields(song, filtering)
            .Select(CacheKeyNormalizer.Normalize)
            .Where(key => key.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();

    /// <summary>The normalised album key a song depends on, or <see langword="null"/> when the album is blank.</summary>
    public static string? RequiredAlbumKey(ClementineSong song)
    {
        var key = CacheKeyNormalizer.Normalize(song.Album);
        return key.Length > 0 ? key : null;
    }

    private static string[] CreditFields(ClementineSong song, FilteringOptions filtering)
        => VariousArtistsFilter.ShouldIgnore(song.AlbumArtist, filtering.VariousArtistsIgnoreList)
            ? [song.Artist, song.Composer]
            : [song.Artist, song.AlbumArtist, song.Composer];
}
