using ConCal.Llm.Prompts;

namespace ConCal.Tests.Llm.Prompts;

/// <summary>Issue #118 / Epic #96 FR-2.3, FR-3.3, FR-4.3: explicit <c>ResponseSchema</c> trees.</summary>
public class LlmResponseSchemasTests
{
    [Fact]
    public void Type_IsInternalStatic()
    {
        var type = typeof(LlmResponseSchemas);

        type.IsPublic.Should().BeFalse();
        type.IsAbstract.Should().BeTrue();
        type.IsSealed.Should().BeTrue();
    }

    [Fact]
    public void DecomposeCredits_HasExactTree()
        => LlmResponseSchemas.DecomposeCredits().ShouldBeBatchSchema(SchemaAssertions.DecomposeCreditsArrayFields);

    [Fact]
    public void ExtractAlbumCurators_HasExactTree()
        => LlmResponseSchemas.ExtractAlbumCurators().ShouldBeBatchSchema(SchemaAssertions.ExtractAlbumCuratorsArrayFields);

    [Fact]
    public void ExtractTitleArtists_HasExactTree()
        => LlmResponseSchemas.ExtractTitleArtists().ShouldBeBatchSchema(SchemaAssertions.ExtractTitleArtistsArrayFields);

    [Fact]
    public void Builders_ReturnFreshInstances_SoMutableSdkSchemasAreNeverShared()
    {
        LlmResponseSchemas.DecomposeCredits().Should().NotBeSameAs(LlmResponseSchemas.DecomposeCredits());
        LlmResponseSchemas.ExtractAlbumCurators().Should().NotBeSameAs(LlmResponseSchemas.ExtractAlbumCurators());
        LlmResponseSchemas.ExtractTitleArtists().Should().NotBeSameAs(LlmResponseSchemas.ExtractTitleArtists());
    }

    [Fact]
    public void Builders_DoNotShareNestedNodes()
    {
        var first = LlmResponseSchemas.DecomposeCredits();
        var second = LlmResponseSchemas.DecomposeCredits();

        first.Properties!["items"].Should().NotBeSameAs(second.Properties!["items"]);
        first.Required.Should().NotBeSameAs(second.Required);
    }
}
