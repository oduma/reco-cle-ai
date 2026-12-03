namespace ConCal.Abstractions;

/// <summary>One raw compilation album name to analyse for curators.</summary>
/// <param name="Id">Caller-assigned correlation id, unique within the batch (CN-2).</param>
/// <param name="RawAlbum">The raw album name.</param>
public sealed record AlbumBatchItem(int Id, string RawAlbum);
