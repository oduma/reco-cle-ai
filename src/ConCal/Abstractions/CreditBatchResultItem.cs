namespace ConCal.Abstractions;

/// <summary>Decomposition of one <see cref="CreditBatchItem"/>.</summary>
/// <remarks>List members compare by reference; this is intentional.</remarks>
/// <param name="Id">The correlation id of the input item (CN-2).</param>
/// <param name="PrimaryArtists">Primary artists, in credit order.</param>
/// <param name="FeaturedArtists">Featured artists, in credit order.</param>
public sealed record CreditBatchResultItem(int Id, IReadOnlyList<string> PrimaryArtists, IReadOnlyList<string> FeaturedArtists);
