namespace ConCal.Domain;

/// <summary>One artist connected to one song, in a specific role and rank.</summary>
public sealed record SongArtistConnection(
    string Title,
    string FilePath,
    string DirectoryPath,
    string Album,
    bool IsCollection,
    string ArtistName,
    int ArtistRankOrder,
    ArtistType ArtistType);
