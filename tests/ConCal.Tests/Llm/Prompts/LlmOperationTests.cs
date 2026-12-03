using ConCal.Llm.Prompts;

namespace ConCal.Tests.Llm.Prompts;

/// <summary>Issue #118: one descriptor per operation (safe name, verbatim prompt, response schema).</summary>
public class LlmOperationTests
{
    [Fact]
    public void Type_IsInternalSealed()
    {
        var type = typeof(LlmOperation);

        type.IsPublic.Should().BeFalse();
        type.IsSealed.Should().BeTrue();
        type.GetConstructors().Should().BeEmpty("descriptors are only the three static instances");
    }

    [Fact]
    public void DecomposeCredits_Descriptor()
    {
        var operation = LlmOperation.DecomposeCredits;

        operation.Name.Should().Be("DecomposeCredits");
        operation.SystemPrompt.Should().Be(ExpectedPrompts.DecomposeCredits);
        operation.Schema.ShouldBeBatchSchema(SchemaAssertions.DecomposeCreditsArrayFields);
    }

    [Fact]
    public void ExtractAlbumCurators_Descriptor()
    {
        var operation = LlmOperation.ExtractAlbumCurators;

        operation.Name.Should().Be("ExtractAlbumCurators");
        operation.SystemPrompt.Should().Be(ExpectedPrompts.ExtractAlbumCurators);
        operation.Schema.ShouldBeBatchSchema(SchemaAssertions.ExtractAlbumCuratorsArrayFields);
    }

    [Fact]
    public void ExtractTitleArtists_Descriptor()
    {
        var operation = LlmOperation.ExtractTitleArtists;

        operation.Name.Should().Be("ExtractTitleArtists");
        operation.SystemPrompt.Should().Be(ExpectedPrompts.ExtractTitleArtists);
        operation.Schema.ShouldBeBatchSchema(SchemaAssertions.ExtractTitleArtistsArrayFields);
    }

    [Fact]
    public void Descriptors_AreSingletons_AndUseTheCanonicalPrompts()
    {
        LlmOperation.DecomposeCredits.Should().BeSameAs(LlmOperation.DecomposeCredits);
        LlmOperation.DecomposeCredits.SystemPrompt.Should().BeSameAs(LlmSystemPrompts.DecomposeCredits);
        LlmOperation.ExtractAlbumCurators.SystemPrompt.Should().BeSameAs(LlmSystemPrompts.ExtractAlbumCurators);
        LlmOperation.ExtractTitleArtists.SystemPrompt.Should().BeSameAs(LlmSystemPrompts.ExtractTitleArtists);
    }

    [Fact]
    public void ToString_ReturnsSafeName_NeverThePrompt()
    {
        LlmOperation.DecomposeCredits.ToString().Should().Be("DecomposeCredits");
        LlmOperation.ExtractAlbumCurators.ToString().Should().Be("ExtractAlbumCurators");
        LlmOperation.ExtractTitleArtists.ToString().Should().Be("ExtractTitleArtists");
    }
}
