namespace ConCal.Persistence.Entities;

/// <summary>Row of <c>credit_decomposition_cache</c>: cached LLM decomposition of one raw artist credit.</summary>
internal sealed class CreditDecompositionCacheEntity
{
    public string CreditKey { get; set; } = string.Empty;

    public string RawCredit { get; set; } = string.Empty;

    public string PrimaryArtistsJson { get; set; } = string.Empty;

    public string FeaturedArtistsJson { get; set; } = string.Empty;
}
