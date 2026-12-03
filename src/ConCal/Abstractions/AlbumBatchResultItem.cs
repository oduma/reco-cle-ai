namespace ConCal.Abstractions;

/// <summary>Curators identified for one <see cref="AlbumBatchItem"/>.</summary>
/// <remarks>List members compare by reference; this is intentional.</remarks>
/// <param name="Id">The correlation id of the input item (CN-2).</param>
/// <param name="Curators">Curator names; empty when none were found.</param>
public sealed record AlbumBatchResultItem(int Id, IReadOnlyList<string> Curators);
