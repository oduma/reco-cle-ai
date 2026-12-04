using System.Net;
using ConCal.Abstractions;
using ConCal.Tests.Llm.Prompts;
using ConCal.Tests.Llm.TestSupport;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Issue #121 / Epic #96 AC-14 (FR-8.2, CN-4): across every failure path of the DI-composed gateway over the real
/// transport, neither <see cref="LlmBatchException.Message"/> nor the full <c>ToString()</c> chain carries the API key
/// (even when the fake SDK error body echoes it), any system prompt line, any input credit/album/title, or the raw
/// response body - but the message does name the operation.
/// </summary>
public class ConCalLlmRedactionTests
{
    private const string SentinelRawBody = "SENTINEL-RAW-RESPONSE-9c4e-do-not-leak";

    public static IEnumerable<object[]> Paths()
    {
        string[] kinds = ["400", "429-exhausted", "5xx-exhausted", "timeout-exhausted", "network-exhausted", "invalid-json-exhausted", "id-mismatch-exhausted"];
        foreach (var kind in kinds)
        {
            foreach (var name in new[] { GatewayCase.Credits, GatewayCase.Albums, GatewayCase.Titles })
            {
                yield return [kind, name];
            }
        }
    }

    private static string Leaky => SentinelRawBody + " key=" + GatewayComposition.SentinelKey;

    private static RecordingHttpMessageHandler HandlerFor(string kind, GatewayCase @case) => kind switch
    {
        "400" => RecordingHttpMessageHandler.Error(HttpStatusCode.BadRequest, "INVALID_ARGUMENT", Leaky),
        "429-exhausted" => RecordingHttpMessageHandler.Error((HttpStatusCode)429, "RESOURCE_EXHAUSTED", Leaky),
        "5xx-exhausted" => RecordingHttpMessageHandler.Error(HttpStatusCode.ServiceUnavailable, "UNAVAILABLE", Leaky),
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
            case "400":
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

        var expectedRetries = kind == "400" ? 0 : composition.MaxRetries;
        ex.RetryCount.Should().Be(expectedRetries);
        ex.IsTransient.Should().Be(kind != "400");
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
