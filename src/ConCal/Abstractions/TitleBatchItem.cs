namespace ConCal.Abstractions;

/// <summary>One song title to analyse for featured artists and remixers.</summary>
/// <remarks>List members compare by reference; this is intentional.</remarks>
/// <param name="Id">Caller-assigned correlation id, unique within the batch (CN-2).</param>
/// <param name="MainArtists">The song's main artists, given as context.</param>
/// <param name="Title">The raw song title.</param>
public sealed record TitleBatchItem(int Id, IReadOnlyList<string> MainArtists, string Title);
