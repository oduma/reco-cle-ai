using Google.GenAI.Types;
using GType = Google.GenAI.Types.Type;

namespace ConCal.Tests.Llm.Prompts;

/// <summary>
/// Walks a <see cref="Schema"/> tree and asserts it is exactly the Epic #96 FR-2.3 / FR-3.3 / FR-4.3 shape:
/// <c>{ type: OBJECT, properties: { items: { type: ARRAY, items: { type: OBJECT, properties: { id: INTEGER,
/// &lt;arrays&gt;: ARRAY of STRING }, required: [id, &lt;arrays&gt;] } } }, required: [items] }</c>.
/// </summary>
internal static class SchemaAssertions
{
    /// <summary>The three expected item shapes: string-array field names, in spec order.</summary>
    internal static readonly string[] DecomposeCreditsArrayFields = ["primary_artists", "featured_artists"];

    internal static readonly string[] ExtractAlbumCuratorsArrayFields = ["curators"];

    internal static readonly string[] ExtractTitleArtistsArrayFields = ["featured_artists", "remixers"];

    internal static void ShouldBeBatchSchema(this Schema? root, params string[] stringArrayFields)
    {
        root.Should().NotBeNull();
        root!.ShouldHaveNoExtraKeywords();
        root.Type.Should().Be(GType.Object);
        root.Items.Should().BeNull();
        root.Properties.Should().NotBeNull();
        root.Properties!.Keys.Should().BeEquivalentTo(["items"]);
        root.Required.Should().Equal("items");

        var itemsArray = root.Properties["items"];
        itemsArray.ShouldHaveNoExtraKeywords();
        itemsArray.Type.Should().Be(GType.Array);
        itemsArray.Properties.Should().BeNull();
        itemsArray.Required.Should().BeNull();

        var item = itemsArray.Items;
        item.Should().NotBeNull();
        item!.ShouldHaveNoExtraKeywords();
        item.Type.Should().Be(GType.Object);
        item.Items.Should().BeNull();
        item.Properties.Should().NotBeNull();

        string[] expectedKeys = ["id", .. stringArrayFields];
        item.Properties!.Keys.Should().BeEquivalentTo(expectedKeys, "no extra item properties are allowed");
        item.Required.Should().Equal(expectedKeys);

        item.Properties["id"].ShouldBeScalar(GType.Integer);
        foreach (var field in stringArrayFields)
        {
            item.Properties[field].ShouldBeStringArray(field);
        }
    }

    private static void ShouldBeScalar(this Schema schema, GType type)
    {
        schema.ShouldHaveNoExtraKeywords();
        schema.Type.Should().Be(type);
        schema.Items.Should().BeNull();
        schema.Properties.Should().BeNull();
        schema.Required.Should().BeNull();
    }

    private static void ShouldBeStringArray(this Schema schema, string field)
    {
        schema.ShouldHaveNoExtraKeywords();
        schema.Type.Should().Be(GType.Array, $"'{field}' is an array");
        schema.Properties.Should().BeNull();
        schema.Required.Should().BeNull();
        schema.Items.Should().NotBeNull();
        schema.Items!.ShouldBeScalar(GType.String);
    }

    private static void ShouldHaveNoExtraKeywords(this Schema schema)
    {
        schema.AnyOf.Should().BeNull();
        schema.Enum.Should().BeNull();
        schema.Format.Should().BeNull();
        schema.Nullable.Should().BeNull();
        schema.PropertyOrdering.Should().BeNull();
    }
}
