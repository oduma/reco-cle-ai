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

    // ------------------------------------------------------------------ Epic #138 FR-1.4: provider detail

    [Theory]
    [InlineData(403, "PERMISSION_DENIED", "Your API key was reported as leaked. Please use another API key.",
        "Gemini request failed with HTTP 403 (PERMISSION_DENIED): Your API key was reported as leaked. Please use another API key.")]
    [InlineData(403, "PERMISSION_DENIED", "No trailing period",
        "Gemini request failed with HTTP 403 (PERMISSION_DENIED): No trailing period.")]
    [InlineData(403, "PERMISSION_DENIED", "Truncated...",
        "Gemini request failed with HTTP 403 (PERMISSION_DENIED): Truncated...")]
    [InlineData(404, "NOT_FOUND", null, "Gemini request failed with HTTP 404 (NOT_FOUND).")]
    [InlineData(401, null, "Unauthenticated", "Gemini request failed with HTTP 401: Unauthenticated.")]
    [InlineData(401, null, "Unauthenticated.", "Gemini request failed with HTTP 401: Unauthenticated.")]
    [InlineData(500, null, null, "Gemini request failed with HTTP 500.")]
    public void Ctor_WithProviderDetail_FormatsSinglePeriodMessage(
        int status, string? providerStatus, string? providerMessage, string expected)
    {
        var ex = new GeminiTransportException(status, null, providerStatus: providerStatus, providerMessage: providerMessage);

        ex.Message.Should().Be(expected);
        ex.ProviderStatus.Should().Be(providerStatus);
        ex.ProviderMessage.Should().Be(providerMessage);
        ex.InnerException.Should().BeNull();
    }

    [Fact]
    public void Ctor_WithoutStatus_IgnoresProviderDetailInMessage()
    {
        var ex = new GeminiTransportException(null, null, providerStatus: "INTERNAL", providerMessage: "boom");

        ex.Message.Should().Be("Gemini request failed without an HTTP response.");
        ex.ProviderStatus.Should().Be("INTERNAL");
        ex.ProviderMessage.Should().Be("boom");
    }

    [Fact]
    public void Ctor_LegacyArguments_HaveNullProviderDetail()
    {
        var ex = new GeminiTransportException(429, "3", new HttpRequestException("x"));

        ex.ProviderStatus.Should().BeNull();
        ex.ProviderMessage.Should().BeNull();
    }
}
