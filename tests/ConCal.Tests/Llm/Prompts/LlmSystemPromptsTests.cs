using ConCal.Llm.Prompts;

namespace ConCal.Tests.Llm.Prompts;

/// <summary>Issue #118 / Epic #96 FR-2.2, FR-3.2, FR-4.2 (AC-3–AC-5 request side): verbatim system prompts.</summary>
public class LlmSystemPromptsTests
{
    [Fact]
    public void Type_IsInternalStatic()
    {
        var type = typeof(LlmSystemPrompts);

        type.IsPublic.Should().BeFalse();
        type.IsAbstract.Should().BeTrue();
        type.IsSealed.Should().BeTrue();
    }

    [Fact]
    public void DecomposeCredits_MatchesEpicFr22Verbatim()
        => LlmSystemPrompts.DecomposeCredits.Should().Be(ExpectedPrompts.DecomposeCredits);

    [Fact]
    public void ExtractAlbumCurators_MatchesEpicFr32Verbatim()
        => LlmSystemPrompts.ExtractAlbumCurators.Should().Be(ExpectedPrompts.ExtractAlbumCurators);

    [Fact]
    public void ExtractTitleArtists_MatchesEpicFr42Verbatim()
        => LlmSystemPrompts.ExtractTitleArtists.Should().Be(ExpectedPrompts.ExtractTitleArtists);

    public static TheoryData<string> AllPromptNames => new()
    {
        nameof(LlmSystemPrompts.DecomposeCredits),
        nameof(LlmSystemPrompts.ExtractAlbumCurators),
        nameof(LlmSystemPrompts.ExtractTitleArtists),
    };

    private static string PromptByName(string name) => name switch
    {
        nameof(LlmSystemPrompts.DecomposeCredits) => LlmSystemPrompts.DecomposeCredits,
        nameof(LlmSystemPrompts.ExtractAlbumCurators) => LlmSystemPrompts.ExtractAlbumCurators,
        nameof(LlmSystemPrompts.ExtractTitleArtists) => LlmSystemPrompts.ExtractTitleArtists,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };

    [Theory]
    [MemberData(nameof(AllPromptNames))]
    public void Prompt_ContainsNoCarriageReturn(string name)
        => PromptByName(name).Should().NotContain("\r");

    [Theory]
    [MemberData(nameof(AllPromptNames))]
    public void Prompt_HasNoLeadingOrTrailingNewline(string name)
    {
        var prompt = PromptByName(name);

        prompt.Should().NotStartWith("\n").And.NotEndWith("\n");
        prompt.Should().StartWith("You are a strict ");
    }

    [Theory]
    [MemberData(nameof(AllPromptNames))]
    public void Prompt_IsStableAcrossReads(string name)
        => ReferenceEquals(PromptByName(name), PromptByName(name)).Should().BeTrue(
            "each prompt is normalised once into a static field, not recomputed on every read");

    [Fact]
    public void Prompts_PreserveNonAsciiCharacters()
    {
        LlmSystemPrompts.ExtractAlbumCurators.Should().Contain("Saint-Germain-des-Prés Café");
        LlmSystemPrompts.ExtractTitleArtists.Should().Contain("`title`—the audio file");
    }

    [Fact]
    public void DecomposeCredits_PreservesNestedThreeSpaceIndent()
        => LlmSystemPrompts.DecomposeCredits.Should().Contain(
            "\n   - \"Florence and the Machine\" -> primary_artists=[\"Florence and the Machine\"]\n");
}
