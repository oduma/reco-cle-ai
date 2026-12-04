using ConCal.Abstractions;
using ConCal.Llm.Prompts;

namespace ConCal.Tests.Llm.Prompts;

/// <summary>
/// Issue #118 / Epic #96 FR-5: deterministic input validation. Nulls are rejected (never coalesced); empty strings
/// and empty batches are valid.
/// </summary>
public class LlmBatchInputValidatorTests
{
    [Fact]
    public void Type_IsInternalStatic()
    {
        var type = typeof(LlmBatchInputValidator);

        type.IsPublic.Should().BeFalse();
        type.IsAbstract.Should().BeTrue();
        type.IsSealed.Should().BeTrue();
    }

    // ------------------------------------------------------------------ credits

    [Fact]
    public void ValidateCredits_NullBatch_ThrowsArgumentNull()
    {
        var act = () => LlmBatchInputValidator.ValidateCredits(null!);

        act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateCredits_NullElement_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateCredits([new(1, "a"), null!]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateCredits_NullRawCredit_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateCredits([new(1, "a"), new(2, null!)]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateCredits_DuplicateId_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateCredits([new(4, "a"), new(5, "b"), new(4, "c")]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateCredits_ValidBatch_IncludingEmptyStrings_DoesNotThrow()
    {
        var act = () => LlmBatchInputValidator.ValidateCredits([new(1, "Florence and the Machine"), new(2, ""), new(3, " ")]);

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateCredits_EmptyBatch_DoesNotThrow()
    {
        var act = () => LlmBatchInputValidator.ValidateCredits([]);

        act.Should().NotThrow();
    }

    // ------------------------------------------------------------------ albums

    [Fact]
    public void ValidateAlbums_NullBatch_ThrowsArgumentNull()
    {
        var act = () => LlmBatchInputValidator.ValidateAlbums(null!);

        act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateAlbums_NullElement_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateAlbums([new(1, "a"), null!]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateAlbums_NullRawAlbum_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateAlbums([new(1, "a"), new(2, null!)]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateAlbums_DuplicateId_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateAlbums([new(4, "a"), new(5, "b"), new(4, "c")]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateAlbums_ValidBatch_IncludingEmptyStrings_DoesNotThrow()
    {
        var act = () => LlmBatchInputValidator.ValidateAlbums([new(1, "Late Night Tales: Bonobo"), new(2, "")]);

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateAlbums_EmptyBatch_DoesNotThrow()
    {
        var act = () => LlmBatchInputValidator.ValidateAlbums([]);

        act.Should().NotThrow();
    }

    // ------------------------------------------------------------------ titles

    [Fact]
    public void ValidateTitles_NullBatch_ThrowsArgumentNull()
    {
        var act = () => LlmBatchInputValidator.ValidateTitles(null!);

        act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateTitles_NullElement_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateTitles([new(1, ["A"], "t"), null!]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateTitles_NullTitle_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateTitles([new(1, ["A"], "t"), new(2, ["B"], null!)]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateTitles_NullMainArtists_ThrowsArgument_NeverCoalesced()
    {
        var act = () => LlmBatchInputValidator.ValidateTitles([new(1, ["A"], "t"), new(2, null!, "t")]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateTitles_NullEntryInsideMainArtists_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateTitles([new(1, ["A"], "t"), new(2, ["B", null!], "t")]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateTitles_DuplicateId_ThrowsArgument()
    {
        var act = () => LlmBatchInputValidator.ValidateTitles(
            [new(4, ["A"], "a"), new(5, ["B"], "b"), new(4, ["C"], "c")]);

        act.Should().ThrowExactly<ArgumentException>().WithParameterName("batch");
    }

    [Fact]
    public void ValidateTitles_ValidBatch_IncludingEmptyStringsAndEmptyMainArtists_DoesNotThrow()
    {
        var act = () => LlmBatchInputValidator.ValidateTitles(
        [
            new(1, ["Bonobo"], "Cirrus (DJ Koze Remix)"),
            new(2, [], "Teardrop"),
            new(3, ["", "Gorillaz"], ""),
        ]);

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateTitles_EmptyBatch_DoesNotThrow()
    {
        var act = () => LlmBatchInputValidator.ValidateTitles([]);

        act.Should().NotThrow();
    }
}
