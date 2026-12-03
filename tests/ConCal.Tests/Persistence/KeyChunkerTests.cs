using ConCal.Persistence;

namespace ConCal.Tests.Persistence;

public sealed class KeyChunkerTests
{
    [Fact]
    public void MaxParametersPerQuery_Is500()
    {
        KeyChunker.MaxParametersPerQuery.Should().Be(500);
    }

    [Theory]
    [InlineData(0, new int[0])]
    [InlineData(1, new[] { 1 })]
    [InlineData(500, new[] { 500 })]
    [InlineData(501, new[] { 500, 1 })]
    [InlineData(1500, new[] { 500, 500, 500 })]
    [InlineData(1501, new[] { 500, 500, 500, 1 })]
    public void Chunk_DefaultSize_ProducesExpectedChunkSizes(int itemCount, int[] expectedSizes)
    {
        var items = Enumerable.Range(0, itemCount).ToArray();

        var chunks = KeyChunker.Chunk(items).ToList();

        chunks.Select(c => c.Length).Should().Equal(expectedSizes);
        chunks.SelectMany(c => c).Should().Equal(items);
    }

    [Fact]
    public void Chunk_CustomSize_IsHonoured()
    {
        string[] items = ["a", "b", "c", "d", "e"];

        var chunks = KeyChunker.Chunk(items, 2).ToList();

        chunks.Select(c => c.Length).Should().Equal(2, 2, 1);
    }
}
