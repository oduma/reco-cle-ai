using ConCal.Llm.Parsing;

namespace ConCal.Tests.Llm.Parsing;

/// <summary>
/// Issue #119 / Epic #96 FR-6.4, AC-9: batch-local id correspondence (unknown / duplicate / missing) and
/// out-of-order mapping, across all three typed entry points.
/// </summary>
public class LlmResponseParserCorrespondenceTests
{
    private static readonly int[] OneAndTwo = [1, 2];

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_UnknownId_ThrowsUnknownId(ParserOperation operation)
    {
        var text = ParserHarness.ValidEnvelope(operation, 1, 2, 3);

        var ex = ParserHarness.Invoking(operation, text, OneAndTwo)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("unknown id");
        ex.InnerException.Should().BeNull();
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_UnknownIdWithEmptyExpectedSet_ThrowsUnknownId(ParserOperation operation)
    {
        var ex = ParserHarness.Invoking(operation, ParserHarness.ValidEnvelope(operation, 1), [])
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("unknown id");
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_DuplicateId_ThrowsDuplicateId(ParserOperation operation)
    {
        var text = ParserHarness.ValidEnvelope(operation, 1, 2, 1);

        var ex = ParserHarness.Invoking(operation, text, OneAndTwo)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("duplicate id");
        ex.InnerException.Should().BeNull();
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_DuplicateIdThatIsAlsoTheOnlyItem_ThrowsDuplicateId(ParserOperation operation)
    {
        var ex = ParserHarness.Invoking(operation, ParserHarness.ValidEnvelope(operation, 1, 1), [1])
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("duplicate id");
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_OmittedId_ThrowsMissingId(ParserOperation operation)
    {
        var ex = ParserHarness.Invoking(operation, ParserHarness.ValidEnvelope(operation, 1), OneAndTwo)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("missing id");
        ex.InnerException.Should().BeNull();
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_EmptyItemsWithNonEmptyExpectedSet_ThrowsMissingId(ParserOperation operation)
    {
        var ex = ParserHarness.Invoking(operation, "{\"items\":[]}", OneAndTwo)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("missing id");
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_EmptyItemsWithEmptyExpectedSet_ReturnsEmptyList(ParserOperation operation)
    {
        var result = ParserHarness.Parse(operation, "{\"items\":[]}", []);

        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_OutOfOrderItems_MapEachIdToItsOwnFieldsInResponseOrder(ParserOperation operation)
    {
        var fields = ParserHarness.FieldsOf(operation);
        var overridesFor = (string prefix) => fields.ToDictionary(
            f => f,
            f => (string?)$"[\"{prefix}-{f}\"]");
        var text = ParserHarness.Envelope(
            ParserHarness.Item(operation, "2", overridesFor("two")),
            ParserHarness.Item(operation, "1", overridesFor("one")));

        var result = ParserHarness.Parse(operation, text, OneAndTwo);

        result.Select(r => r.Id).Should().Equal(2, 1);
        for (var i = 0; i < fields.Length; i++)
        {
            result[0].Fields[i].Should().Equal($"two-{fields[i]}");
            result[1].Fields[i].Should().Equal($"one-{fields[i]}");
        }
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_ExpectedIdsInAnyCollectionOrder_AreAccepted(ParserOperation operation)
    {
        var result = ParserHarness.Parse(
            operation,
            ParserHarness.ValidEnvelope(operation, 10, 30, 20),
            new HashSet<int> { 20, 10, 30 });

        result.Select(r => r.Id).Should().Equal(10, 30, 20);
    }
}
