// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #47, Epic #3):
//   sealed class LlmProviderException(string providerName, string message, int? statusCode = null,
//       bool isTransientConnectionFailure = false, Exception? innerException = null) : Exception
//     - ProviderName, StatusCode, IsTransientConnectionFailure preserved.
//     - IsRateLimited => StatusCode == 429.
//     - Lives outside any *.Abstractions namespace (PortContractTests).
// -----------------------------------------------------------------------------
using Reco.Application.LibraryIntegration.Exceptions;

namespace Reco.Application.Tests.LibraryIntegration;

public class LlmProviderExceptionTests
{
    [Fact]
    public void Status429_IsRateLimited()
    {
        var exception = new LlmProviderException("Gemini", "Too many requests", statusCode: 429);

        exception.StatusCode.Should().Be(429);
        exception.IsRateLimited.Should().BeTrue();
    }

    [Theory]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(428)]
    public void OtherStatusCodes_AreNotRateLimited(int statusCode)
    {
        var exception = new LlmProviderException("Gemini", "Failure", statusCode: statusCode);

        exception.IsRateLimited.Should().BeFalse();
    }

    [Fact]
    public void NullStatusCode_IsNotRateLimited()
    {
        var exception = new LlmProviderException("Ollama", "Connection refused");

        exception.StatusCode.Should().BeNull();
        exception.IsRateLimited.Should().BeFalse();
    }

    [Fact]
    public void TransientConnectionFailure_FlagIsSet()
    {
        var exception = new LlmProviderException("Ollama", "Connection refused", isTransientConnectionFailure: true);

        exception.IsTransientConnectionFailure.Should().BeTrue();
    }

    [Fact]
    public void TransientConnectionFailure_DefaultsToFalse()
    {
        var exception = new LlmProviderException("Gemini", "Bad request", statusCode: 400);

        exception.IsTransientConnectionFailure.Should().BeFalse();
    }

    [Fact]
    public void ProviderName_MessageAndInnerException_ArePreserved()
    {
        var inner = new HttpRequestException("socket closed");

        var exception = new LlmProviderException("Gemini", "Gemini call failed", 503, isTransientConnectionFailure: false, inner);

        exception.ProviderName.Should().Be("Gemini");
        exception.Message.Should().Be("Gemini call failed");
        exception.InnerException.Should().BeSameAs(inner);
        exception.StatusCode.Should().Be(503);
    }

    [Fact]
    public void InnerException_DefaultsToNull()
    {
        new LlmProviderException("Gemini", "Failure").InnerException.Should().BeNull();
    }

    [Fact]
    public void Type_DoesNotLiveInAnAbstractionsNamespace()
    {
        typeof(LlmProviderException).Namespace.Should().Be("Reco.Application.LibraryIntegration.Exceptions");
    }
}
