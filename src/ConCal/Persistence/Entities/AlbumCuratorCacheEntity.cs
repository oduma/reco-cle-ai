namespace ConCal.Persistence.Entities;

/// <summary>Row of <c>album_curator_cache</c>: cached LLM curator extraction for one collection album.</summary>
internal sealed class AlbumCuratorCacheEntity
{
    public string AlbumKey { get; set; } = string.Empty;

    public string RawAlbum { get; set; } = string.Empty;

    public string CuratorsJson { get; set; } = string.Empty;
}
