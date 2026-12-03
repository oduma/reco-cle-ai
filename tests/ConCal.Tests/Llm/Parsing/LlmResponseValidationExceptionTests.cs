using System.Text.Json;
using ConCal.Llm.Parsing;

namespace ConCal.Tests.Llm.Parsing;

/// <summary>Issue #119 / Epic #96 FR-6: the retryable, leak-free response validation failure.</summary>
public class LlmResponseValidationExceptionTests
{
    private const string Sentinel = "SENTINEL-SECRET-7d2e-do-not-leak";

    [Fact]
    public void Type_IsSealedInternalException()
    {
        var type = typeof(LlmResponseValidationException);

        type.IsSealed.Should().BeTrue();
        type.IsPublic.Should().BeFalse();
        type.BaseType.Should().Be(typeof(Exception));
    }

    [Theory]
    [InlineData("empty response")]
    [InlineData("unknown id")]
    [InlineData("curators missing or not an array")]
    public void Ctor_WithoutInner_ExposesCategoryAsMessage(string category)
    {
        var ex = new LlmResponseValidationException(category);

        ex.Category.Should().Be(category);
        ex.Message.Should().Be(category);
        ex.InnerException.Should().BeNull();
    }

    [Fact]
    public void Ctor_WithInnerJsonException_KeepsInnerButNeverCopiesItsMessage()
    {
        var inner = new JsonException(Sentinel);

        var ex = new LlmResponseValidationException("invalid JSON", inner);

        ex.Category.Should().Be("invalid JSON");
        ex.Message.Should().Be("invalid JSON");
        ex.Message.Should().NotContain(Sentinel);
        ex.InnerException.Should().BeSameAs(inner);
    }
}
