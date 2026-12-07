using System.Collections.Concurrent;
using ConCal.Abstractions;
using ConCal.Domain;
using ConCal.Pipeline.Planning;
using ConCal.Tests.Pipeline.Stages.TestSupport;

namespace ConCal.Tests.Pipeline.Stages;

/// <summary>
/// Issue #141 / Epic #138 FR-3, AC-9..AC-11: a single HTTP 401/403/404 batch failure halts the run immediately
/// (one gateway call, one actionable <c>[CRT]</c> line, fatal-error halt reason) in every Pass 1 stage, while 400
/// and transient failures stay governed by <c>MaxConsecutiveBatchFailures</c>.
/// </summary>
public sealed class FatalFailFastStageTests
{
    private const string AuthCrt =
        "[CRT] Run halted immediately on fatal HTTP {0} (authentication/permission error); check GEMINI_API_KEY and Gemini API access before retrying. No further batches will be started.";

    private const string ModelCrt =
        "[CRT] Run halted immediately on fatal HTTP 404 (model/endpoint not found); verify Llm:Model in configuration before retrying. No further batches will be started.";

    private static readonly Dictionary<string, CreditDecomposition> CreditCache = new(StringComparer.Ordinal)
    {
        ["artist a"] = new("artist a", "Artist A", ["Main A"], []),
    };

    private static string ExpectedCrt(int status) => status == 404 ? ModelCrt : string.Format(System.Globalization.CultureInfo.InvariantCulture, AuthCrt, status);

    private static LlmBatchException Fatal(int status) =>
        new($"Op failed after 0 retries: HTTP {status}.", isTransient: false, retryCount: 0, httpStatusCode: status);

    private static List<CreditWorkItem> Credits(int count) =>
        [.. Enumerable.Range(1, count).Select(i => new CreditWorkItem($"c{i}", $"Raw {i}"))];

    private static List<AlbumWorkItem> Albums(int count) =>
        [.. Enumerable.Range(1, count).Select(i => new AlbumWorkItem($"a{i}", $"Album {i}"))];

    private static List<ClementineSong> Songs(int count) =>
        [.. Enumerable.Range(1, count).Select(i => new ClementineSong($"file:///music/Pop/{i}.mp3", $"Title {i}", "Artist A", "", "", ""))];

    private static void AssertHalted(StageHarness h, int status, int gatewayCalls, string method)
    {
        h.Gateway.ReceivedCalls().Count(c => c.GetMethodInfo().Name == method).Should().Be(gatewayCalls);
        h.StderrLines.Where(l => l.StartsWith("[CRT]", StringComparison.Ordinal)).Should().Equal(ExpectedCrt(status));
        h.StderrLines.Count(l => l.StartsWith("[ERR]", StringComparison.Ordinal)).Should().Be(1);
        h.State.IsFatalErrorHalted.Should().BeTrue();
        h.State.IsCircuitBreakerTripped.Should().BeFalse();
        h.State.IsHalted.Should().BeTrue();
        h.State.StageToken.IsCancellationRequested.Should().BeTrue();
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task Stage1A_FatalStatus_HaltsAfterOneCall(int status)
    {
        using var h = new StageHarness(llm => llm.CreditBatchSize = 1);
        h.OnCredits((_, _) => Task.FromException<LlmBatchResult<CreditBatchResultItem>>(Fatal(status)));

        var telemetry = await h.CreditStage().RunAsync(Credits(5), new ConcurrentDictionary<string, CreditDecomposition>(), h.State);

        AssertHalted(h, status, 1, nameof(IConCalLlmGateway.DecomposeCreditsAsync));
        telemetry.FailedBatches.Should().Be(1);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task Stage1B_FatalStatus_HaltsAfterOneCall(int status)
    {
        using var h = new StageHarness(llm => llm.AlbumBatchSize = 1);
        h.OnAlbums((_, _) => Task.FromException<LlmBatchResult<AlbumBatchResultItem>>(Fatal(status)));

        await h.AlbumStage().RunAsync(Albums(5), new ConcurrentDictionary<string, AlbumCuratorResult>(), h.State);

        AssertHalted(h, status, 1, nameof(IConCalLlmGateway.ExtractAlbumCuratorsAsync));
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task Stage1C_FatalStatus_HaltsAfterOneCall_AndCommitsNothing(int status)
    {
        using var h = new StageHarness(llm => llm.TrackBatchSize = 1);
        h.OnTitles((_, _) => Task.FromException<LlmBatchResult<TitleBatchResultItem>>(Fatal(status)));

        var result = await h.TrackStage().RunAsync(Songs(5), CreditCache, new Dictionary<string, AlbumCuratorResult>(), h.State);

        AssertHalted(h, status, 1, nameof(IConCalLlmGateway.ExtractTitleArtistsAsync));
        result.CommittedTracks.Should().Be(0);
        h.Store.ReceivedCalls().Should().NotContain(c => c.GetMethodInfo().Name == nameof(IConnectionsStore.CommitTrackBatchAsync));
    }

    [Fact]
    public async Task FatalStatus_EvenAtThresholdOne_ReportsFatalNotCircuitBreaker()
    {
        using var h = new StageHarness(llm =>
        {
            llm.CreditBatchSize = 1;
            llm.MaxConsecutiveBatchFailures = 1;
        });
        h.OnCredits((_, _) => Task.FromException<LlmBatchResult<CreditBatchResultItem>>(Fatal(403)));

        await h.CreditStage().RunAsync(Credits(3), new ConcurrentDictionary<string, CreditDecomposition>(), h.State);

        AssertHalted(h, 403, 1, nameof(IConCalLlmGateway.DecomposeCreditsAsync));
        h.StderrLines.Should().NotContain(l => l.Contains("Circuit breaker", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(400, false)]
    [InlineData(429, true)]
    [InlineData(503, true)]
    public async Task IsolatedNonFatalFailure_DoesNotHalt_SubsequentBatchesRun(int status, bool transient)
    {
        using var h = new StageHarness(llm => llm.CreditBatchSize = 1);
        var calls = 0;
        h.OnCredits((items, _) => Interlocked.Increment(ref calls) == 1
            ? Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException("x", transient, 0, status))
            : StageHarness.EchoCredits(items));
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();

        await h.CreditStage().RunAsync(Credits(4), cache, h.State);

        calls.Should().Be(4);
        cache.Should().HaveCount(3);
        h.State.IsHalted.Should().BeFalse();
        h.StderrLines.Should().NotContain(l => l.StartsWith("[CRT]", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ConcurrentFatalFailures_LogExactlyOneCrt()
    {
        using var h = new StageHarness(llm =>
        {
            llm.CreditBatchSize = 1;
            llm.MaxConcurrency = 4;
        });
        var arrived = 0;
        var allIn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.OnCredits(async (_, _) =>
        {
            if (Interlocked.Increment(ref arrived) == 4)
            {
                allIn.SetResult();
            }

            await allIn.Task.WaitAsync(TimeSpan.FromSeconds(10));
            throw Fatal(403);
        });

        await h.CreditStage().RunAsync(Credits(8), new ConcurrentDictionary<string, CreditDecomposition>(), h.State);

        h.StderrLines.Where(l => l.StartsWith("[CRT]", StringComparison.Ordinal)).Should().Equal(ExpectedCrt(403));
        h.Gateway.ReceivedCalls().Should().HaveCount(4, "no new batch starts once the run is halted");
        h.State.IsFatalErrorHalted.Should().BeTrue();
    }
}
