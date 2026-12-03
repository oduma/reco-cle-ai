namespace ConCal.Domain;

/// <summary>
/// A song's file location: the raw value exactly as stored by Clementine, its decoded and
/// slash-normalised parent directory, and whether that directory marks a collection.
/// </summary>
public sealed record ParsedSongPath(string RawFilePath, string DirectoryPath, bool IsCollection);
