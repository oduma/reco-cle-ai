using ConCal.Pipeline.Planning;

namespace ConCal.Tests.Pipeline.Planning;

public sealed class BatcherTests
{
    private static readonly int[] Five = [1, 2, 3, 4, 5];

    [Fact]
    public void SizeOne_GivesSingletonBatches()
        => Batcher.Partition(Five, 1).Should().BeEquivalentTo(
            new[] { new[] { 1 }, [2], [3], [4], [5] }, o => o.WithStrictOrdering());

    [Fact]
    public void ExactMultiple_GivesEqualContiguousBatches()
        => Batcher.Partition([1, 2, 3, 4, 5, 6], 3).Should().BeEquivalentTo(
            new[] { new[] { 1, 2, 3 }, [4, 5, 6] }, o => o.WithStrictOrdering());

    [Fact]
    public void Remainder_GoesInFinalShorterBatch()
        => Batcher.Partition(Five, 2).Should().BeEquivalentTo(
            new[] { new[] { 1, 2 }, [3, 4], [5] }, o => o.WithStrictOrdering());

    [Fact]
    public void SizeLargerThanCount_GivesOneBatch()
        => Batcher.Partition(Five, 50).Should().BeEquivalentTo(
            new[] { Five }, o => o.WithStrictOrdering());

    [Fact]
    public void EmptyInput_GivesEmptyList()
        => Batcher.Partition(Array.Empty<int>(), 4).Should().BeEmpty();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SizeBelowOne_Throws(int batchSize)
    {
        var act = () => Batcher.Partition(Five, batchSize);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("batchSize");
    }
}
