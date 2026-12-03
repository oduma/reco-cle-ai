namespace ConCal.Persistence;

/// <summary>
/// Splits key sets into bounded chunks so every <c>IN (...)</c> query stays well under SQLite's
/// host-parameter limit. Thin wrapper over <see cref="Enumerable.Chunk{TSource}(IEnumerable{TSource}, int)"/>.
/// </summary>
internal static class KeyChunker
{
    /// <summary>Maximum keys bound into a single query.</summary>
    public const int MaxParametersPerQuery = 500;

    public static IEnumerable<T[]> Chunk<T>(IReadOnlyCollection<T> items, int size = MaxParametersPerQuery) =>
        items.Chunk(size);
}
