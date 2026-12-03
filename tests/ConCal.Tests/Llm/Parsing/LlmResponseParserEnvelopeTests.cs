using System.Text.Json;
using ConCal.Llm.Parsing;

namespace ConCal.Tests.Llm.Parsing;

/// <summary>
/// Issue #119 / Epic #96 FR-6.1, AC-8: empty, non-JSON, truncated, non-object root and items-envelope failures,
/// run across all three typed entry points.
/// </summary>
public class LlmResponseParserEnvelopeTests
{
    private static readonly int[] OneId = [1];

    [Fact]
    public void Type_IsInternalStatic()
    {
        var type = typeof(LlmResponseParser);

        type.IsPublic.Should().BeFalse();
        type.IsAbstract.Should().BeTrue();
        type.IsSealed.Should().BeTrue();
    }

    public static TheoryData<ParserOperation, string?> EmptyResponses() => Cross([null, "", "   ", "\t\r\n "]);

    [Theory]
    [MemberData(nameof(EmptyResponses))]
    public void Parse_NullEmptyOrWhitespace_ThrowsEmptyResponse(ParserOperation operation, string? text)
    {
        var ex = ParserHarness.Invoking(operation, text, OneId)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("empty response");
        ex.Category.Should().Be("empty response");
        ex.InnerException.Should().BeNull();
    }

    public static TheoryData<ParserOperation, string?> InvalidJson() =>
        Cross(["{", "{\"items\":[{\"id\":1", "not json", "{\"items\":[]}}", "{\"items\":[],}"]);

    [Theory]
    [MemberData(nameof(InvalidJson))]
    public void Parse_InvalidOrTruncatedJson_ThrowsInvalidJsonWithJsonExceptionInner(ParserOperation operation, string? text)
    {
        var ex = ParserHarness.Invoking(operation, text, OneId)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("invalid JSON");
        ex.Category.Should().Be("invalid JSON");
        ex.InnerException.Should().BeAssignableTo<JsonException>();
    }

    public static TheoryData<ParserOperation, string?> NonObjectRoots() =>
        Cross(["[]", "\"x\"", "42", "null", "true", "[{\"items\":[]}]"]);

    [Theory]
    [MemberData(nameof(NonObjectRoots))]
    public void Parse_RootNotObject_ThrowsRootIsNotAnObject(ParserOperation operation, string? text)
    {
        var ex = ParserHarness.Invoking(operation, text, OneId)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("root is not an object");
        ex.InnerException.Should().BeNull();
    }

    public static TheoryData<ParserOperation, string?> BadItems() => Cross(
    [
        "{}",
        "{\"items\":{}}",
        "{\"items\":null}",
        "{\"items\":\"[]\"}",
        "{\"items\":1}",
        "{\"Items\":[]}",
        "{\"other\":[]}",
    ]);

    [Theory]
    [MemberData(nameof(BadItems))]
    public void Parse_ItemsMissingOrNotArray_ThrowsItemsProblem(ParserOperation operation, string? text)
    {
        var ex = ParserHarness.Invoking(operation, text, OneId)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("items missing or not an array");
        ex.InnerException.Should().BeNull();
    }

    public static TheoryData<ParserOperation, string?> NonObjectItems() => Cross(
    [
        "{\"items\":[1]}",
        "{\"items\":[null]}",
        "{\"items\":[\"x\"]}",
        "{\"items\":[[]]}",
        "{\"items\":[true]}",
    ]);

    [Theory]
    [MemberData(nameof(NonObjectItems))]
    public void Parse_ItemNotObject_ThrowsItemIsNotAnObject(ParserOperation operation, string? text)
    {
        var ex = ParserHarness.Invoking(operation, text, OneId)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("item is not an object");
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_NonObjectItemAfterValidItem_ThrowsItemIsNotAnObject(ParserOperation operation)
    {
        var text = ParserHarness.Envelope(ParserHarness.Item(operation, "1"), "7");

        var ex = ParserHarness.Invoking(operation, text, [1, 2])
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("item is not an object");
    }

    internal static TheoryData<ParserOperation, string?> Cross(string?[] texts)
    {
        var data = new TheoryData<ParserOperation, string?>();
        foreach (var operation in ParserHarness.AllOperations)
        {
            foreach (var text in texts)
            {
                data.Add(operation, text);
            }
        }

        return data;
    }
}
