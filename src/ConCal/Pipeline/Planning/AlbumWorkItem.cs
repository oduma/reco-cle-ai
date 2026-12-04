namespace ConCal.Pipeline.Planning;

/// <summary>A distinct album to curate in Stage 1B: its cache key and the first-seen trimmed raw value.</summary>
internal sealed record AlbumWorkItem(string AlbumKey, string RawAlbum);
