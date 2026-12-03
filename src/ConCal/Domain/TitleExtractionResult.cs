namespace ConCal.Domain;

/// <summary>Featured artists and remixers extracted from a song title.</summary>
/// <remarks>List members compare by reference; this is intentional.</remarks>
public sealed record TitleExtractionResult(
    IReadOnlyList<string> FeaturedArtists,
    IReadOnlyList<string> Remixers)
{
    /// <summary>A shared result with no featured artists and no remixers.</summary>
    public static TitleExtractionResult Empty { get; } = new([], []);
}
