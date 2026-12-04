using ConCal.Llm.Parsing;

namespace ConCal.Tests.Llm.Parsing;

/// <summary>
/// Issue #119 / Epic #96 FR-6.2, FR-6.3, AC-8: per-item id/field/element validation and string sanitization across
/// all three typed entry points.
/// </summary>
public class LlmResponseParserItemTests
{
    // ------------------------------------------------------------------ id

    public static TheoryData<ParserOperation, string?> BadIds()
    {
        var data = new TheoryData<ParserOperation, string?>();
        foreach (var operation in ParserHarness.AllOperations)
        {
            // null => id property omitted entirely.
            foreach (var idJson in new string?[] { null, "\"1\"", "1.5", "null", "true", "false", "2147483648", "-2147483649", "[1]", "{}" })
            {
                data.Add(operation, idJson);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(BadIds))]
    public void Parse_IdMissingOrNotInt32_ThrowsIdProblem(ParserOperation operation, string? idJson)
    {
        var text = ParserHarness.Envelope(ParserHarness.Item(operation, idJson));

        var ex = ParserHarness.Invoking(operation, text, [1])
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be("id missing or not a 32-bit integer");
        ex.InnerException.Should().BeNull();
    }

    [Theory]
    [InlineData(ParserOperation.Credits, int.MaxValue)]
    [InlineData(ParserOperation.Albums, int.MinValue)]
    [InlineData(ParserOperation.Titles, 0)]
    public void Parse_Int32BoundaryIds_AreAccepted(ParserOperation operation, int id)
    {
        var result = ParserHarness.Parse(operation, ParserHarness.ValidEnvelope(operation, id), [id]);

        result.Should().ContainSingle().Which.Id.Should().Be(id);
    }

    // ------------------------------------------------------------------ required fields

    public static TheoryData<ParserOperation, string, string?> BadFieldValues()
    {
        var data = new TheoryData<ParserOperation, string, string?>();
        foreach (var operation in ParserHarness.AllOperations)
        {
            foreach (var field in ParserHarness.FieldsOf(operation))
            {
                // null => property omitted entirely.
                foreach (var valueJson in new string?[] { null, "null", "{}", "\"Bonobo\"", "1", "true" })
                {
                    data.Add(operation, field, valueJson);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(BadFieldValues))]
    public void Parse_RequiredFieldMissingOrNotArray_ThrowsFieldProblem(
        ParserOperation operation,
        string field,
        string? valueJson)
    {
        var item = ParserHarness.Item(operation, "1", new Dictionary<string, string?> { [field] = valueJson });

        var ex = ParserHarness.Invoking(operation, ParserHarness.Envelope(item), [1])
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be($"{field} missing or not an array");
        ex.InnerException.Should().BeNull();
    }

    [Fact]
    public void ParseCredits_FeaturedArtistsUsedInPlaceOfPrimary_ReportsPrimaryArtists()
    {
        // Albums/Titles field names are not accepted as substitutes for Credits field names.
        var text = "{\"items\":[{\"id\":1,\"featured_artists\":[],\"curators\":[],\"remixers\":[]}]}";

        var act = () => LlmResponseParser.ParseCredits(text, [1]);

        act.Should().ThrowExactly<LlmResponseValidationException>()
            .WithMessage("primary_artists missing or not an array");
    }

    [Fact]
    public void ParseAlbums_OtherOperationsFieldsOnly_ReportsCurators()
    {
        var text = "{\"items\":[{\"id\":1,\"primary_artists\":[],\"featured_artists\":[],\"remixers\":[]}]}";

        var act = () => LlmResponseParser.ParseAlbums(text, [1]);

        act.Should().ThrowExactly<LlmResponseValidationException>()
            .WithMessage("curators missing or not an array");
    }

    [Fact]
    public void ParseTitles_CamelCaseRemixers_ReportsRemixers()
    {
        var text = "{\"items\":[{\"id\":1,\"featured_artists\":[],\"Remixers\":[]}]}";

        var act = () => LlmResponseParser.ParseTitles(text, [1]);

        act.Should().ThrowExactly<LlmResponseValidationException>()
            .WithMessage("remixers missing or not an array");
    }

    // ------------------------------------------------------------------ array elements

    public static TheoryData<ParserOperation, string, string> NonStringElements()
    {
        var data = new TheoryData<ParserOperation, string, string>();
        foreach (var operation in ParserHarness.AllOperations)
        {
            foreach (var field in ParserHarness.FieldsOf(operation))
            {
                foreach (var arrayJson in new[] { "[null]", "[1]", "[{}]", "[[]]", "[true]", "[\"Bonobo\",1]", "[\"a\",[\"b\"]]" })
                {
                    data.Add(operation, field, arrayJson);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(NonStringElements))]
    public void Parse_NonStringElement_ThrowsNonStringElement(ParserOperation operation, string field, string arrayJson)
    {
        var item = ParserHarness.Item(operation, "1", new Dictionary<string, string?> { [field] = arrayJson });

        var ex = ParserHarness.Invoking(operation, ParserHarness.Envelope(item), [1])
            .Should().ThrowExactly<LlmResponseValidationException>().Which;

        ex.Message.Should().Be($"{field} contains a non-string element");
        ex.InnerException.Should().BeNull();
    }

    // ------------------------------------------------------------------ sanitization

    public static TheoryData<ParserOperation, string> EveryField()
    {
        var data = new TheoryData<ParserOperation, string>();
        foreach (var operation in ParserHarness.AllOperations)
        {
            foreach (var field in ParserHarness.FieldsOf(operation))
            {
                data.Add(operation, field);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryField))]
    public void Parse_TrimsDropsEmptiesAndPreservesOrder(ParserOperation operation, string field)
    {
        var item = ParserHarness.Item(
            operation,
            "1",
            new Dictionary<string, string?> { [field] = "[\"  Bonobo  \", \"\", \"   \", \"DJ Koze\"]" });

        var result = ParserHarness.Parse(operation, ParserHarness.Envelope(item), [1]);

        var fieldIndex = Array.IndexOf(ParserHarness.FieldsOf(operation), field);
        var single = result.Should().ContainSingle().Which;
        single.Id.Should().Be(1);
        single.Fields[fieldIndex].Should().Equal("Bonobo", "DJ Koze");
        for (var i = 0; i < single.Fields.Length; i++)
        {
            if (i != fieldIndex)
            {
                single.Fields[i].Should().BeEmpty();
            }
        }
    }

    [Theory]
    [MemberData(nameof(EveryField))]
    public void Parse_NeverSplitsOnDelimiters(ParserOperation operation, string field)
    {
        var item = ParserHarness.Item(
            operation,
            "1",
            new Dictionary<string, string?>
            {
                [field] = "[\"Simon & Garfunkel\", \"Earth, Wind & Fire\", \"Daft Punk / Pharrell Williams\", \"Gorillaz feat. De La Soul\", \"A; B\"]",
            });

        var result = ParserHarness.Parse(operation, ParserHarness.Envelope(item), [1]);

        var fieldIndex = Array.IndexOf(ParserHarness.FieldsOf(operation), field);
        result.Should().ContainSingle().Which.Fields[fieldIndex].Should().Equal(
            "Simon & Garfunkel",
            "Earth, Wind & Fire",
            "Daft Punk / Pharrell Williams",
            "Gorillaz feat. De La Soul",
            "A; B");
    }

    [Theory]
    [MemberData(nameof(EveryField))]
    public void Parse_TrimsTabsAndNewlinesButKeepsInnerWhitespace(ParserOperation operation, string field)
    {
        var item = ParserHarness.Item(
            operation,
            "1",
            new Dictionary<string, string?> { [field] = "[\"\\t Nick  Cave \\r\\n\", \"\\n\\t\"]" });

        var result = ParserHarness.Parse(operation, ParserHarness.Envelope(item), [1]);

        var fieldIndex = Array.IndexOf(ParserHarness.FieldsOf(operation), field);
        result.Should().ContainSingle().Which.Fields[fieldIndex].Should().Equal("Nick  Cave");
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_EmptyArrays_YieldEmptyLists(ParserOperation operation)
    {
        var result = ParserHarness.Parse(operation, ParserHarness.ValidEnvelope(operation, 1), [1]);

        var single = result.Should().ContainSingle().Which;
        single.Fields.Should().HaveCount(ParserHarness.FieldsOf(operation).Length);
        single.Fields.Should().AllSatisfy(f => f.Should().BeEmpty());
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_UnicodeEscapes_AreDecoded(ParserOperation operation)
    {
        var field = ParserHarness.FieldsOf(operation)[0];
        var item = ParserHarness.Item(operation, "1", new Dictionary<string, string?> { [field] = "[\"Bj\\u00F6rk\"]" });

        var result = ParserHarness.Parse(operation, ParserHarness.Envelope(item), [1]);

        result.Should().ContainSingle().Which.Fields[0].Should().Equal("Bj\u00F6rk");
    }

    // ------------------------------------------------------------------ extra properties

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_ExtraPropertiesOnRootAndItems_AreIgnored(ParserOperation operation)
    {
        var field = ParserHarness.FieldsOf(operation)[0];
        var item = ParserHarness.Item(
            operation,
            "1",
            new Dictionary<string, string?> { [field] = "[\"Bonobo\"]" },
            extraProperties: "\"notes\":\"x\",\"confidence\":0.9,\"nested\":{\"a\":[1,null]},\"extra\":null");
        var text = "{\"model\":\"m\",\"items\":[" + item + "],\"usage\":{\"tokens\":3},\"warnings\":[1,true,null]}";

        var result = ParserHarness.Parse(operation, text, [1]);

        var single = result.Should().ContainSingle().Which;
        single.Id.Should().Be(1);
        single.Fields[0].Should().Equal("Bonobo");
    }

    [Theory]
    [InlineData(ParserOperation.Credits)]
    [InlineData(ParserOperation.Albums)]
    [InlineData(ParserOperation.Titles)]
    public void Parse_SurroundingWhitespace_IsAccepted(ParserOperation operation)
    {
        var text = "\r\n  " + ParserHarness.ValidEnvelope(operation, 1) + "  \n";

        var result = ParserHarness.Parse(operation, text, [1]);

        result.Should().ContainSingle().Which.Id.Should().Be(1);
    }
}
