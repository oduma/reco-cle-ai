namespace ConCal.Domain;

/// <summary>The curators identified for a compilation album.</summary>
/// <remarks>List members compare by reference; this is intentional.</remarks>
public sealed record AlbumCuratorResult(
    string AlbumKey,
    string RawAlbum,
    IReadOnlyList<string> Curators);
