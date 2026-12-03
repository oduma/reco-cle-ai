namespace ConCal.Domain;

/// <summary>
/// Assembles the ranked artist connections for one song using the deterministic six-tier rules
/// (main, featured, album-artist curator, album curator, composer, remixer).
/// </summary>
public static class SongArtistAssembler
{
    public static IReadOnlyList<SongArtistConnection> Assemble(
        ClementineSong song,
        ParsedSongPath parsedPath,
        IReadOnlyDictionary<string, CreditDecomposition> creditCache,
        IReadOnlyDictionary<string, AlbumCuratorResult> albumCache,
        TitleExtractionResult? titleExtraction,
        IReadOnlyCollection<string> variousArtistsIgnoreList)
    {
        ArgumentNullException.ThrowIfNull(song);
        ArgumentNullException.ThrowIfNull(parsedPath);
        ArgumentNullException.ThrowIfNull(creditCache);
        ArgumentNullException.ThrowIfNull(albumCache);
        ArgumentNullException.ThrowIfNull(variousArtistsIgnoreList);

        var title = titleExtraction ?? TitleExtractionResult.Empty;
        var rows = new List<SongArtistConnection>();
        HashSet<string> none = [];

        var artistCredit = LookUp(creditCache, song.Artist);

        // Tier 1: main artists.
        var tier1 = Emit(rows, song, parsedPath, ArtistType.MainArtist, none,
            artistCredit?.PrimaryArtists ?? []);

        // Tier 2: featured artists from the credit, then from the title.
        Emit(rows, song, parsedPath, ArtistType.FeaturedArtist, tier1,
            artistCredit?.FeaturedArtists ?? [], title.FeaturedArtists);

        // Tier 3: album-artist curators, unless the album artist is a "Various Artists" placeholder.
        var albumArtistCredit = VariousArtistsFilter.ShouldIgnore(song.AlbumArtist, variousArtistsIgnoreList)
            ? null
            : LookUp(creditCache, song.AlbumArtist);
        var tier3 = Emit(rows, song, parsedPath, ArtistType.Curator, tier1,
            albumArtistCredit?.PrimaryArtists ?? [], albumArtistCredit?.FeaturedArtists ?? []);

        // Tier 4: album curators; Tier 2 artists are intentionally not suppressed here.
        HashSet<string> tier1Or3 = new(tier1, StringComparer.OrdinalIgnoreCase);
        tier1Or3.UnionWith(tier3);
        Emit(rows, song, parsedPath, ArtistType.Curator, tier1Or3,
            LookUp(albumCache, song.Album)?.Curators ?? []);

        // Tier 5: composers, no cross-tier suppression.
        var composerCredit = LookUp(creditCache, song.Composer);
        Emit(rows, song, parsedPath, ArtistType.Composer, none,
            composerCredit?.PrimaryArtists ?? [], composerCredit?.FeaturedArtists ?? []);

        // Tier 6: remixers, no cross-tier suppression.
        Emit(rows, song, parsedPath, ArtistType.Remixer, none, title.Remixers);

        return rows;
    }

    private static TValue? LookUp<TValue>(IReadOnlyDictionary<string, TValue> cache, string? field)
        where TValue : class
    {
        var key = CacheKeyNormalizer.Normalize(field);
        return key.Length > 0 && cache.TryGetValue(key, out var value) ? value : null;
    }

    /// <summary>
    /// Appends one row per trimmed, non-blank, not-suppressed candidate (deduplicated within the tier,
    /// first-seen casing wins) and returns the set of names emitted by this tier.
    /// </summary>
    private static HashSet<string> Emit(
        List<SongArtistConnection> rows,
        ClementineSong song,
        ParsedSongPath parsedPath,
        ArtistType artistType,
        IReadOnlySet<string> suppressed,
        params IReadOnlyList<string>[] sources)
    {
        HashSet<string> emitted = new(StringComparer.OrdinalIgnoreCase);
        foreach (var source in sources)
        {
            foreach (var candidate in source)
            {
                if (string.IsNullOrWhiteSpace(candidate))
                {
                    continue;
                }

                var name = candidate.Trim();
                if (suppressed.Contains(name) || !emitted.Add(name))
                {
                    continue;
                }

                rows.Add(new SongArtistConnection(
                    song.Title,
                    parsedPath.RawFilePath,
                    parsedPath.DirectoryPath,
                    song.Album,
                    parsedPath.IsCollection,
                    name,
                    rows.Count + 1,
                    artistType));
            }
        }

        return emitted;
    }
}
