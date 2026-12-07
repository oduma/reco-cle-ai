using System.Net;
using System.Text.Json;
using ConCal.Abstractions;
using ConCal.Tests.Llm.Prompts;
using ConCal.Tests.Llm.TestSupport;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Issue #121 / Epic #96 AC-14 (FR-8.2, CN-4): across every failure path of the DI-composed gateway over the real
/// transport, neither <see cref="LlmBatchException.Message"/> nor the full <c>ToString()</c> chain carries the API key
/// (even when the fake SDK error body echoes it), any system prompt line, any input credit/album/title, or the raw
/// response body - but the message does name the operation.
/// Epic #138 AC-7: the key echoed inside a structured <c>error.message</c> is redacted, while the raw sentinel placed
/// in extra JSON fields or non-JSON bodies never surfaces.
/// </summary>
public class ConCalLlmRedactionTests
{
    private const string SentinelRawBody = "SENTINEL-RAW-RESPONSE-9c4e-do-not-leak";

    public static IEnumerable<object[]> Paths()
    {
        string[] kinds = ["400", "403", "429-exhausted", "5xx-exhausted", "timeout-exhausted", "network-exhausted", "invalid-json-exhausted", "id-mismatch-exhausted"];
        foreach (var kind in kinds)
        {
            foreach (var name in new[] { GatewayCase.Credits, GatewayCase.Albums, GatewayCase.Titles })
            {
                yield return [kind, name];
            }
        }
    }

    private static string Leaky => SentinelRawBody + " key=" + GatewayComposition.SentinelKey;

    /// <summary>The key is echoed in <c>error.message</c>; the raw sentinel hides in fields that must never be read.</summary>
    private static string StructuredLeakyBody(HttpStatusCode status, string apiStatus) => JsonSerializer.Serialize(new
    {
        error = new
        {
            code = (int)status,
            message = "echo key=" + GatewayComposition.SentinelKey,
            status = apiStatus,
            details = new[] { Leaky },
            errors = Leaky,
        },
        raw = Leaky,
    });

    private static RecordingHttpMessageHandler Structured(HttpStatusCode status, string apiStatus) =>
        RecordingHttpMessageHandler.RawError(status, StructuredLeakyBody(status, apiStatus));

    private static RecordingHttpMessageHandler HandlerFor(string kind, GatewayCase @case) => kind switch
    {
        "400" => Structured(HttpStatusCode.BadRequest, "INVALID_ARGUMENT"),
        "403" => Structured(HttpStatusCode.Forbidden, "PERMISSION_DENIED"),
        "429-exhausted" => Structured((HttpStatusCode)429, "RESOURCE_EXHAUSTED"),
        "5xx-exhausted" => RecordingHttpMessageHandler.RawError(
            HttpStatusCode.ServiceUnavailable, "<html>" + Leaky + "</html>", "text/html"),
        "timeout-exhausted" => new RecordingHttpMessageHandler(async (_, ct) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            throw new Xunit.Sdk.XunitException("unreachable");
        }),
        // A real HttpRequestException (no response received) carries no body; it is kept as the inner cause.
        "network-exhausted" => RecordingHttpMessageHandler.Throwing(new HttpRequestException("Connection refused")),
        "invalid-json-exhausted" => new RecordingHttpMessageHandler(
            (_, _) => Task.FromResult(GatewayComposition.GeminiText("{ not json " + Leaky))),
        "id-mismatch-exhausted" => new RecordingHttpMessageHandler(
            (_, _) => Task.FromResult(GatewayComposition.GeminiText(@case.UnknownIdResponse(Leaky)))),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static async Task DriveAsync(string kind, GatewayComposition composition, Task run)
    {
        switch (kind)
        {
            case "400" or "403":
                return;
            case "timeout-exhausted":
                await composition.Clock.AdvanceWhenPendingAsync(GatewayComposition.AttemptTimeout, run);
                await composition.Clock.AdvanceWhenPendingAsync(GatewayComposition.FirstBackoff, run);
                await composition.Clock.AdvanceWhenPendingAsync(GatewayComposition.AttemptTimeout, run);
                return;
            default:
                await composition.Clock.AdvanceWhenPendingAsync(GatewayComposition.FirstBackoff, run);
                return;
        }
    }

    private static IEnumerable<string> ForbiddenFragments()
    {
        yield return GatewayComposition.SentinelKey;
        yield return SentinelRawBody;
        yield return GatewayCase.SentinelCredit;
        yield return GatewayCase.SentinelAlbum;
        yield return GatewayCase.SentinelTitle;
        yield return GatewayCase.SentinelMainArtist;
        foreach (var line in ExpectedPrompts.DecomposeCreditsLines
                     .Concat(ExpectedPrompts.ExtractAlbumCuratorsLines)
                     .Concat(ExpectedPrompts.ExtractTitleArtistsLines))
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                yield return line.Trim();
            }
        }
    }

    [Theory]
    [MemberData(nameof(Paths))]
    public async Task FailureMessage_NeverLeaks_AndNamesTheOperation(string kind, string name)
    {
        var @case = GatewayCase.Get(name);
        var handler = HandlerFor(kind, @case);
        using var composition = new GatewayComposition(handler);

        var run = composition.Start(@case, BatchKind.Sentinel);
        await DriveAsync(kind, composition, run);
        var act = () => composition.Finish(run);

        var ex = (await act.Should().ThrowExactlyAsync<LlmBatchException>()).Which;
        ex.Message.Should().Contain(name);
        var chain = ex.ToString();
        foreach (var fragment in ForbiddenFragments())
        {
            ex.Message.Should().NotContain(fragment);
            chain.Should().NotContain(fragment, "the full exception chain (inner exceptions included) must be leak-free");
        }

        var expectedDetail = kind switch
        {
            "400" => "HTTP 400 (INVALID_ARGUMENT): echo key=[REDACTED].",
            "403" => "HTTP 403 (PERMISSION_DENIED): echo key=[REDACTED].",
            "429-exhausted" => "HTTP 429 (RESOURCE_EXHAUSTED): echo key=[REDACTED].",
            "5xx-exhausted" => "HTTP 503.",
            _ => null,
        };
        if (expectedDetail is not null)
        {
            ex.Message.Should().EndWith("retries: " + expectedDetail, "safe provider diagnostics must surface cleanly");
        }

        var permanent = kind is "400" or "403";
        var expectedRetries = permanent ? 0 : composition.MaxRetries;
        ex.RetryCount.Should().Be(expectedRetries);
        ex.IsTransient.Should().Be(!permanent);
        handler.CallCount.Should().Be(expectedRetries + 1);
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task NetworkFailure_LeakyInnerText_NeverReachesTheMessage(string name)
    {
        var @case = GatewayCase.Get(name);
        var handler = RecordingHttpMessageHandler.Throwing(new HttpRequestException(Leaky));
        using var composition = new GatewayComposition(handler);

        var run = composition.Start(@case, BatchKind.Sentinel);
        await composition.Clock.AdvanceWhenPendingAsync(GatewayComposition.FirstBackoff, run);
        var act = () => composition.Finish(run);

        var ex = (await act.Should().ThrowExactlyAsync<LlmBatchException>()).Which;
        ex.Message.Should().Contain(name);
        foreach (var fragment in ForbiddenFragments())
        {
            ex.Message.Should().NotContain(fragment);
        }
    }

    [Theory]
    [InlineData(GatewayCase.Credits)]
    [InlineData(GatewayCase.Albums)]
    [InlineData(GatewayCase.Titles)]
    public async Task SentinelInputs_ReachTheWire_SoTheRedactionAssertionsAreMeaningful(string name)
    {
        var @case = GatewayCase.Get(name);
        var handler = new RecordingHttpMessageHandler(
            (_, _) => Task.FromResult(GatewayComposition.GeminiText(@case.SentinelValidResponse)));
        using var composition = new GatewayComposition(handler);

        var outcome = await composition.Finish(composition.Start(@case, BatchKind.Sentinel));

        outcome.RetryCount.Should().Be(0);
        var body = handler.RequestBodies.Should().ContainSingle().Subject!;
        body.Should().Contain(name switch
        {
            GatewayCase.Credits => GatewayCase.SentinelCredit,
            GatewayCase.Albums => GatewayCase.SentinelAlbum,
            _ => GatewayCase.SentinelTitle,
        });
    }
}
