using ConCal.Llm.Prompts;
using Google.GenAI.Types;

namespace ConCal.Tests.Llm.Prompts;

/// <summary>Issue #118 / Epic #96 FR-1.3: the single <see cref="GenerateContentConfig"/> factory.</summary>
public class GenerateContentConfigFactoryTests
{
    private const string Prompt = "PROMPT-SENTINEL\nline two é";

    [Fact]
    public void Type_IsInternalStatic()
    {
        var type = typeof(GenerateContentConfigFactory);

        type.IsPublic.Should().BeFalse();
        type.IsAbstract.Should().BeTrue();
        type.IsSealed.Should().BeTrue();
    }

    [Fact]
    public void Create_SetsJsonMimeType()
        => GenerateContentConfigFactory.Create(Prompt, new Schema()).ResponseMimeType.Should().Be("application/json");

    [Fact]
    public void Create_SetsGivenSchema_AsResponseSchema_NotJsonSchema()
    {
        var schema = LlmResponseSchemas.DecomposeCredits();

        var config = GenerateContentConfigFactory.Create(Prompt, schema);

        config.ResponseSchema.Should().NotBeNull().And.BeSameAs(schema);
        config.ResponseJsonSchema.Should().BeNull();
    }

    [Fact]
    public void Create_SetsSystemInstruction_WithSinglePromptPart()
    {
        var config = GenerateContentConfigFactory.Create(Prompt, new Schema());

        config.SystemInstruction.Should().NotBeNull();
        config.SystemInstruction!.Parts.Should().NotBeNull().And.HaveCount(1);
        config.SystemInstruction.Parts![0].Text.Should().Be(Prompt);
    }

    [Fact]
    public void Create_LeavesSamplingParametersUnset()
    {
        var config = GenerateContentConfigFactory.Create(Prompt, new Schema());

        config.Temperature.Should().BeNull();
        config.TopP.Should().BeNull();
        config.TopK.Should().BeNull();
    }

    [Fact]
    public void Create_ReturnsFreshConfigPerCall()
        => GenerateContentConfigFactory.Create(Prompt, new Schema())
            .Should().NotBeSameAs(GenerateContentConfigFactory.Create(Prompt, new Schema()));

    [Fact]
    public void Create_NullPrompt_Throws()
    {
        var act = () => GenerateContentConfigFactory.Create(null!, new Schema());

        act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("systemPrompt");
    }

    [Fact]
    public void Create_NullSchema_Throws()
    {
        var act = () => GenerateContentConfigFactory.Create(Prompt, null!);

        act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("schema");
    }
}
