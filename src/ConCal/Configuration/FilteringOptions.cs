namespace ConCal.Configuration;

/// <summary>Artist-name filtering. An empty ignore list is valid.</summary>
public sealed class FilteringOptions
{
    public const string SectionName = "Filtering";

    public List<string> VariousArtistsIgnoreList { get; set; } =
        ["VA", "V.A.", "Various", "Various Artists", "Various Artist", "Compilation"];
}
