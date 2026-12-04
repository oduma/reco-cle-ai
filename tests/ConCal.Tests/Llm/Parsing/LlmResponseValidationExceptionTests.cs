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
    public void Type_HasNoConstructorAcceptingAnInnerException()
    {
        // System.Text.Json messages echo offending characters and property paths from the response body, so a
        // JsonException must never be chained where ex.ToString() would surface it.
        var parameters = typeof(LlmResponseValidationException)
            .GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .SelectMany(c => c.GetParameters());

        parameters.Should().OnlyContain(p => p.ParameterType == typeof(string));
    }
}
