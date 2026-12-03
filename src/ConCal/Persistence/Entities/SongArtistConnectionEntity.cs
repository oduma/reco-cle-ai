namespace ConCal.Persistence.Entities;

/// <summary>
/// Row of <c>song_artist_connections</c>. <see cref="ArtistType"/> holds the canonical database string;
/// the store maps it with <c>ArtistTypeExtensions</c> rather than an EF value converter.
/// </summary>
internal sealed class SongArtistConnectionEntity
{
    public string Title { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public string DirectoryPath { get; set; } = string.Empty;

    public string Album { get; set; } = string.Empty;

    public bool IsCollection { get; set; }

    public string ArtistName { get; set; } = string.Empty;

    public int ArtistRankOrder { get; set; }

    public string ArtistType { get; set; } = string.Empty;
}
