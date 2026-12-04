using Google.GenAI.Types;
using GType = Google.GenAI.Types.Type;

namespace ConCal.Llm.Prompts;

/// <summary>Builds the explicit response schemas (Epic #96 FR-2.3, FR-3.3, FR-4.3). Each call returns a new tree.</summary>
internal static class LlmResponseSchemas
{
    public static Schema DecomposeCredits() => BatchSchema("primary_artists", "featured_artists");

    public static Schema ExtractAlbumCurators() => BatchSchema("curators");

    public static Schema ExtractTitleArtists() => BatchSchema("featured_artists", "remixers");

    /// <summary>
    /// <c>{ type: OBJECT, properties: { items: ARRAY of OBJECT { id: INTEGER, &lt;fields&gt;: ARRAY of STRING } },
    /// required: [items] }</c>, with every item field required.
    /// </summary>
    private static Schema BatchSchema(params string[] stringArrayFields)
    {
        var itemProperties = new Dictionary<string, Schema> { ["id"] = new Schema { Type = GType.Integer } };
        foreach (var field in stringArrayFields)
        {
            itemProperties[field] = new Schema { Type = GType.Array, Items = new Schema { Type = GType.String } };
        }

        var item = new Schema
        {
            Type = GType.Object,
            Properties = itemProperties,
            Required = ["id", .. stringArrayFields],
        };

        return new Schema
        {
            Type = GType.Object,
            Properties = new Dictionary<string, Schema> { ["items"] = new Schema { Type = GType.Array, Items = item } },
            Required = ["items"],
        };
    }
}
