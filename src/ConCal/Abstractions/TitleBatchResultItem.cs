namespace ConCal.Abstractions;

/// <summary>Featured artists and remixers extracted from one <see cref="TitleBatchItem"/>.</summary>
/// <remarks>List members compare by reference; this is intentional.</remarks>
/// <param name="Id">The correlation id of the input item (CN-2).</param>
/// <param name="FeaturedArtists">Featured artists found in the title.</param>
/// <param name="Remixers">Remixers found in the title.</param>
public sealed record TitleBatchResultItem(int Id, IReadOnlyList<string> FeaturedArtists, IReadOnlyList<string> Remixers);
