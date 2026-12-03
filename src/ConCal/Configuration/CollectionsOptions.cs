namespace ConCal.Configuration;

/// <summary>Collection detection by path token. An empty token list disables collection matching.</summary>
public sealed class CollectionsOptions
{
    public const string SectionName = "Collections";

    public List<string> PathMatchTokens { get; set; } = ["Pop-Compilations", "SXSW", "Late Night Tales"];

    public bool CaseSensitive { get; set; }
}
