namespace ConCal.Domain;

/// <summary>A raw artist credit decomposed into primary and featured artists.</summary>
/// <remarks>List members compare by reference; this is intentional.</remarks>
public sealed record CreditDecomposition(
    string CreditKey,
    string RawCredit,
    IReadOnlyList<string> PrimaryArtists,
    IReadOnlyList<string> FeaturedArtists);
