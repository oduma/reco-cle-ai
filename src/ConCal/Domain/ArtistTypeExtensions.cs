namespace ConCal.Domain;

/// <summary>Maps <see cref="ArtistType"/> to and from its canonical database string.</summary>
public static class ArtistTypeExtensions
{
    private const string MainArtistValue = "main artist";
    private const string FeaturedArtistValue = "featured artist";
    private const string CuratorValue = "curator";
    private const string ComposerValue = "composer";
    private const string RemixerValue = "remixer";

    public static string ToDatabaseValue(this ArtistType type) => type switch
    {
        ArtistType.MainArtist => MainArtistValue,
        ArtistType.FeaturedArtist => FeaturedArtistValue,
        ArtistType.Curator => CuratorValue,
        ArtistType.Composer => ComposerValue,
        ArtistType.Remixer => RemixerValue,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Undefined artist type."),
    };

    /// <summary>Parses a canonical database value using an exact ordinal match.</summary>
    public static ArtistType ParseDatabaseValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return value switch
        {
            MainArtistValue => ArtistType.MainArtist,
            FeaturedArtistValue => ArtistType.FeaturedArtist,
            CuratorValue => ArtistType.Curator,
            ComposerValue => ArtistType.Composer,
            RemixerValue => ArtistType.Remixer,
            _ => throw new ArgumentException($"Unknown artist type database value '{value}'.", nameof(value)),
        };
    }
}
