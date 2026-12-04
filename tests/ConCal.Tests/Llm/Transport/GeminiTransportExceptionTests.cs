using ConCal.Llm.Transport;

namespace ConCal.Tests.Llm.Transport;

/// <summary>Issue #117 / Epic #96 FR-1: the normalized, leak-free transport failure.</summary>
public class GeminiTransportExceptionTests
{
    private const string Sentinel = "SENTINEL-SECRET-91c4-do-not-leak";

    [Fact]
    public void Type_IsSealedInternalException()
    {
        var type = typeof(GeminiTransportException);

        type.IsSealed.Should().BeTrue();
        type.IsPublic.Should().BeFalse();
        type.BaseType.Should().Be(typeof(Exception));
    }

    [Theory]
    [InlineData(429, "Gemini request failed with HTTP 429.")]
    [InlineData(503, "Gemini request failed with HTTP 503.")]
    [InlineData(400, "Gemini request failed with HTTP 400.")]
    public void Ctor_WithStatus_ExposesStatusAndFixedMessage(int status, string expectedMessage)
    {
        var inner = new InvalidOperationException(Sentinel);

        var ex = new GeminiTransportException(status, "12", inner);

        ex.HttpStatusCode.Should().Be(status);
        ex.RetryAfter.Should().Be("12");
        ex.Message.Should().Be(expectedMessage);
        ex.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void Ctor_WithoutStatus_UsesFixedNoResponseMessage()
    {
        var inner = new HttpRequestException(Sentinel);

        var ex = new GeminiTransportException(null, null, inner);

        ex.HttpStatusCode.Should().BeNull();
        ex.RetryAfter.Should().BeNull();
        ex.Message.Should().Be("Gemini request failed without an HTTP response.");
        ex.InnerException.Should().BeSameAs(inner);
    }

    [Theory]
    [InlineData(503, "7", "Gemini request failed with HTTP 503.")]
    [InlineData(null, null, "Gemini request failed without an HTTP response.")]
    public void Ctor_WithoutInner_HasNullInnerException(int? status, string? retryAfter, string expectedMessage)
    {
        var ex = new GeminiTransportException(status, retryAfter);

        ex.HttpStatusCode.Should().Be(status);
        ex.RetryAfter.Should().Be(retryAfter);
        ex.Message.Should().Be(expectedMessage);
        ex.InnerException.Should().BeNull();
        ex.ToString().Should().NotContain(Sentinel);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(null)]
    public void Message_NeverCopiesInnerExceptionText(int? status)
    {
        var ex = new GeminiTransportException(status, Sentinel, new InvalidOperationException(Sentinel));

        ex.Message.Should().NotContain(Sentinel);
    }
}
