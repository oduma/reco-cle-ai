using Google.GenAI.Types;

namespace ConCal.Llm.Prompts;

/// <summary>Describes one LLM operation: its safe name, verbatim system prompt and response schema.</summary>
internal sealed class LlmOperation
{
    private LlmOperation(string name, string systemPrompt, Schema schema)
    {
        Name = name;
        SystemPrompt = systemPrompt;
        Schema = schema;
    }

    public static LlmOperation DecomposeCredits { get; } = new(
        nameof(DecomposeCredits), LlmSystemPrompts.DecomposeCredits, LlmResponseSchemas.DecomposeCredits());

    public static LlmOperation ExtractAlbumCurators { get; } = new(
        nameof(ExtractAlbumCurators), LlmSystemPrompts.ExtractAlbumCurators, LlmResponseSchemas.ExtractAlbumCurators());

    public static LlmOperation ExtractTitleArtists { get; } = new(
        nameof(ExtractTitleArtists), LlmSystemPrompts.ExtractTitleArtists, LlmResponseSchemas.ExtractTitleArtists());

    /// <summary>The safe operation name used for diagnostics.</summary>
    public string Name { get; }

    public string SystemPrompt { get; }

    public Schema Schema { get; }

    /// <summary>Returns the safe operation name; never the prompt.</summary>
    public override string ToString() => Name;
}
