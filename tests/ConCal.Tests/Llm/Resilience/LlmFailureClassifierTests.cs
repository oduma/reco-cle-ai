using System.Net;
using ConCal.Llm.Parsing;
using ConCal.Llm.Resilience;
using ConCal.Tests.Llm.TestSupport;
using Polly.Timeout;

namespace ConCal.Tests.Llm.Resilience;

/// <summary>Issue #120 / Epic #96 FR-7.1: the failure classification matrix.</summary>
public class LlmFailureClassifierTests
{
    private const string Sentinel = ExecutorHarness.Sentinel;

    public static TheoryData<string, bool, int?, string> Matrix => new()
    {
        { "transport:429", true, 429, "HTTP 429" },
        { "transport:500", true, 500, "HTTP 500" },
        { "transport:502", true, 502, "HTTP 502" },
        { "transport:503", true, 503, "HTTP 503" },
        { "transport:504", true, 504, "HTTP 504" },
        { "transport:599", true, 599, "HTTP 599" },
        { "transport:400", false, 400, "HTTP 400" },
        { "transport:401", false, 401, "HTTP 401" },
        { "transport:403", false, 403, "HTTP 403" },
        { "transport:404", false, 404, "HTTP 404" },
        { "transport:499", false, 499, "HTTP 499" },
        { "transport:600", false, 600, "HTTP 600" },
        { "transport:null", true, null, "network error" },
        { "http-request", true, null, "network error" },
        { "http-request:503", true, 503, "HTTP 503" },
        { "http-request:429", true, 429, "HTTP 429" },
        { "http-request:400", false, 400, "HTTP 400" },
        { "io", true, null, "network error" },
        { "timeout-rejected", true, null, "timeout" },
        { "operation-canceled", true, null, "timeout" },
        { "task-canceled", true, null, "timeout" },
        { "validation:invalid JSON", true, null, "invalid JSON response: invalid JSON" },
        { "validation:unknown id", true, null, "invalid JSON response: unknown id" },
        { "unexpected", false, null, "unexpected error" },
    };

    private static Exception Build(string kind)
    {
        var inner = new InvalidOperationException(Sentinel);
        var (head, arg) = kind.IndexOf(':') is var i and >= 0 ? (kind[..i], kind[(i + 1)..]) : (kind, null);
        return head switch
        {
            "transport" => new ConCal.Llm.Transport.GeminiTransportException(
                arg == "null" ? null : int.Parse(arg!, System.Globalization.CultureInfo.InvariantCulture), Sentinel, inner),
            "http-request" when arg is null => new HttpRequestException(Sentinel, inner),
            "http-request" => new HttpRequestException(Sentinel, inner, (HttpStatusCode)int.Parse(arg, System.Globalization.CultureInfo.InvariantCulture)),
            "io" => new IOException(Sentinel, inner),
            "timeout-rejected" => new TimeoutRejectedException(Sentinel, inner),
            "operation-canceled" => new OperationCanceledException(Sentinel, inner),
            "task-canceled" => new TaskCanceledException(Sentinel, inner),
            "validation" => new LlmResponseValidationException(arg!),
            _ => new InvalidOperationException(Sentinel, inner),
        };
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public void Classify_MatchesFailureMatrix(string kind, bool retryable, int? status, string category)
    {
        // Exact equality also proves the category never echoes the sentinel exception text.
        LlmFailureClassifier.Classify(Build(kind)).Should().Be(new LlmFailure(retryable, status, category));
    }

    [Fact]
    public void Classify_TransportWithProviderDetail_CarriesIt()
    {
        var ex = new ConCal.Llm.Transport.GeminiTransportException(
            403, null, providerStatus: "PERMISSION_DENIED", providerMessage: "Key leaked.");

        LlmFailureClassifier.Classify(ex)
            .Should().Be(new LlmFailure(false, 403, "HTTP 403", "PERMISSION_DENIED", "Key leaked."));
    }

    [Theory]
    [InlineData(null, null, null, "timeout", "timeout.")]
    [InlineData(403, null, null, "HTTP 403", "HTTP 403.")]
    [InlineData(403, "PERMISSION_DENIED", "Key leaked.", "HTTP 403", "HTTP 403 (PERMISSION_DENIED): Key leaked.")]
    [InlineData(403, "PERMISSION_DENIED", "Key leaked", "HTTP 403", "HTTP 403 (PERMISSION_DENIED): Key leaked.")]
    [InlineData(403, "PERMISSION_DENIED", "Cut...", "HTTP 403", "HTTP 403 (PERMISSION_DENIED): Cut...")]
    [InlineData(404, "NOT_FOUND", null, "HTTP 404", "HTTP 404 (NOT_FOUND).")]
    [InlineData(401, null, "Bad creds", "HTTP 401", "HTTP 401: Bad creds.")]
    public void Describe_EndsWithExactlyOnePeriod(
        int? status, string? providerStatus, string? providerMessage, string category, string expected)
    {
        new LlmFailure(false, status, category, providerStatus, providerMessage).Describe().Should().Be(expected);
    }
}
