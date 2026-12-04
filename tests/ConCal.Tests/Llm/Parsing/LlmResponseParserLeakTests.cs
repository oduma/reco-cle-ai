using ConCal.Llm.Parsing;

namespace ConCal.Tests.Llm.Parsing;

/// <summary>
/// Issue #119 / Epic #96 FR-6, AC-8: no failure message ever echoes response text, artist strings, or id values.
/// </summary>
public class LlmResponseParserLeakTests
{
    private const string Sentinel = "SENTINEL-SECRET-4b8a-do-not-leak";

    private static readonly string[] SafeCategories =
    [
        "empty response",
        "invalid JSON",
        "root is not an object",
        "items missing or not an array",
        "item is not an object",
        "id missing or not a 32-bit integer",
        "primary_artists missing or not an array",
        "featured_artists missing or not an array",
        "curators missing or not an array",
        "remixers missing or not an array",
        "primary_artists contains a non-string element",
        "featured_artists contains a non-string element",
        "curators contains a non-string element",
        "remixers contains a non-string element",
        "unknown id",
        "duplicate id",
        "missing id",
    ];

    public static TheoryData<ParserOperation, string, int[]> LeakyResponses()
    {
        var data = new TheoryData<ParserOperation, string, int[]>();
        foreach (var operation in ParserHarness.AllOperations)
        {
            var field = ParserHarness.FieldsOf(operation)[0];
            var sentinelField = new Dictionary<string, string?> { [field] = $"[\"{Sentinel}\"]" };

            data.Add(operation, $"{{\"{Sentinel}\":", [1]);
            data.Add(operation, Sentinel, [1]);

            // System.Text.Json echoes an invalid literal's full text in JsonException.Message.
            data.Add(operation, "t" + Sentinel, [1]);
            data.Add(operation, $"{{\"items\":[f{Sentinel}]}}", [1]);
            data.Add(operation, $"\"{Sentinel}\"", [1]);
            data.Add(operation, $"{{\"items\":\"{Sentinel}\"}}", [1]);
            data.Add(operation, $"{{\"items\":[\"{Sentinel}\"]}}", [1]);
            data.Add(operation, ParserHarness.Envelope(ParserHarness.Item(operation, $"\"{Sentinel}\"")), [1]);
            data.Add(operation, ParserHarness.Envelope(ParserHarness.Item(operation, "1", new Dictionary<string, string?> { [field] = $"\"{Sentinel}\"" })), [1]);
            data.Add(operation, ParserHarness.Envelope(ParserHarness.Item(operation, "1", new Dictionary<string, string?> { [field] = $"[\"{Sentinel}\",{{\"{Sentinel}\":1}}]" })), [1]);
            data.Add(operation, ParserHarness.Envelope(ParserHarness.Item(operation, "987654", sentinelField)), [1]);
            data.Add(operation, ParserHarness.Envelope(ParserHarness.Item(operation, "1", sentinelField), ParserHarness.Item(operation, "1", sentinelField)), [1]);
            data.Add(operation, ParserHarness.Envelope(ParserHarness.Item(operation, "1", sentinelField)), [1, 987654]);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(LeakyResponses))]
    public void Parse_Failure_MessageIsSafeCategoryAndNeverEchoesBody(ParserOperation operation, string text, int[] expectedIds)
    {
        var ex = ParserHarness.Invoking(operation, text, expectedIds)
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().NotContain(Sentinel);
        ex.Message.Should().NotContain("987654");
        ex.ToString().Should().NotContain(Sentinel, "the full exception chain must not echo the body either");
        ex.ToString().Should().NotContain("987654");
        ex.Message.Should().BeOneOf(SafeCategories);
        ex.Category.Should().Be(ex.Message);
    }
}
