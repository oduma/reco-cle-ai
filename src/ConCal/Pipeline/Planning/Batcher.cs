namespace ConCal.Pipeline.Planning;

/// <summary>Splits work into deterministic, contiguous, order-preserving batches.</summary>
internal static class Batcher
{
    public static IReadOnlyList<IReadOnlyList<T>> Partition<T>(IReadOnlyList<T> items, int batchSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);

        return items.Chunk(batchSize).ToList<IReadOnlyList<T>>();
    }
}
