using Google.GenAI.Types;

namespace ConCal.Llm.Prompts;

/// <summary>Builds the per-request <see cref="GenerateContentConfig"/> (Epic #96 FR-1.3). No sampling parameters.</summary>
internal static class GenerateContentConfigFactory
{
    private const string JsonMimeType = "application/json";

    public static GenerateContentConfig Create(string systemPrompt, Schema schema)
    {
        ArgumentNullException.ThrowIfNull(systemPrompt);
        ArgumentNullException.ThrowIfNull(schema);

        return new GenerateContentConfig
        {
            SystemInstruction = new Content { Parts = [new Part { Text = systemPrompt }] },
            ResponseMimeType = JsonMimeType,
            ResponseSchema = schema,
        };
    }
}
