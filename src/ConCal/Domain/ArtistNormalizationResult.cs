namespace ConCal.Domain;

/// <summary>
/// Outcome of the Pass 2 artist-name normalization: the raw-name to canonical-name rename map
/// (raw names already canonical are excluded) and the before/after distinct-name statistics.
/// </summary>
public sealed record ArtistNormalizationResult(
    IReadOnlyDictionary<string, string> RenameMap,
    int DistinctBefore,
    int MergedVariants,
    int DistinctAfter,
    int RenamedVariants);
