namespace ConCal.Configuration;

/// <summary>Normalization pass switches.</summary>
public sealed class NormalizationOptions
{
    public const string SectionName = "Normalization";

    public bool RunPass2OnCompletion { get; set; } = true;

    public bool StripLeadingTheForMatching { get; set; }
}
