using System.Collections.Concurrent;
using ConCal.Abstractions;
using ConCal.Domain;
using ConCal.Pipeline.Planning;
using ConCal.Tests.Pipeline.Stages.TestSupport;

namespace ConCal.Tests.Pipeline.Stages;

public sealed class CreditDecompositionStageTests
{
    private const string Method = nameof(IConCalLlmGateway.DecomposeCreditsAsync);

    private static List<CreditWorkItem> Credits(int count) =>
        [.. Enumerable.Range(1, count).Select(i => new CreditWorkItem($"c{i}", $"Raw {i}"))];

    private static IReadOnlyCollection<CreditDecomposition> UpsertArg(StageHarness h, int call) =>
        (IReadOnlyCollection<CreditDecomposition>)h.Store.ReceivedCalls()
            .Where(c => c.GetMethodInfo().Name == nameof(IConnectionsStore.UpsertCreditDecompositionsAsync))
            .ElementAt(call).GetArguments()[0]!;

    [Fact]
    public async Task Success_SplitsAtBatchSize_AssignsPerBatchIds_PersistsWithNoneAndCaches()
    {
        using var h = new StageHarness(llm => llm.CreditBatchSize = 2);
        h.OnCredits((items, _) => StageHarness.EchoCredits(items, retryCount: 1));
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();

        var telemetry = await h.CreditStage().RunAsync(Credits(5), cache, h.State);

        var batches = h.GatewayBatches<CreditBatchItem>(Method);
        batches.Select(b => b.Count).Should().Equal(2, 2, 1);
        batches.Should().AllSatisfy(b => b.Select(i => i.Id).Should().Equal(Enumerable.Range(0, b.Count)));
        batches.SelectMany(b => b.Select(i => i.RawCredit)).Should().Equal("Raw 1", "Raw 2", "Raw 3", "Raw 4", "Raw 5");

        await h.Store.Received(3).UpsertCreditDecompositionsAsync(Arg.Any<IReadOnlyCollection<CreditDecomposition>>(), CancellationToken.None);
        UpsertArg(h, 0).Select(d => (d.CreditKey, d.RawCredit, d.PrimaryArtists.Single(), d.FeaturedArtists.Single()))
            .Should().Equal(("c1", "Raw 1", "P:Raw 1", "F:Raw 1"), ("c2", "Raw 2", "P:Raw 2", "F:Raw 2"));

        cache.Keys.Should().BeEquivalentTo(["c1", "c2", "c3", "c4", "c5"]);
        cache["c5"].PrimaryArtists.Should().Equal("P:Raw 5");
        telemetry.TotalBatches.Should().Be(3);
        telemetry.ItemsTotal.Should().Be(5);
        telemetry.Requests.Should().Be(3);
        telemetry.Retries.Should().Be(3);
        telemetry.ItemsResolved.Should().Be(5);
        telemetry.FailedBatches.Should().Be(0);
        h.Stderr.ToString().Should().BeEmpty();
    }

    [Fact]
    public async Task Success_PersistsBeforeCaching()
    {
        using var h = new StageHarness();
        h.OnCredits((items, _) => StageHarness.EchoCredits(items));
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();
        bool? cachedDuringUpsert = null;
        h.Store.UpsertCreditDecompositionsAsync(default!, default).ReturnsForAnyArgs(_ =>
        {
            cachedDuringUpsert = cache.ContainsKey("c1");
            return Task.CompletedTask;
        });

        await h.CreditStage().RunAsync(Credits(1), cache, h.State);

        cachedDuringUpsert.Should().BeFalse();
        cache.Should().ContainKey("c1");
    }

    [Fact]
    public async Task Success_MatchesOutOfOrderResultsById_IgnoresUnknownIds_FirstDuplicateWins()
    {
        using var h = new StageHarness(llm => llm.CreditBatchSize = 3);
        h.OnCredits((_, _) => Task.FromResult(new LlmBatchResult<CreditBatchResultItem>(
        [
            new(99, ["Unknown"], []),
            new(2, ["Third"], []),
            new(0, ["First"], []),
            new(0, ["Duplicate"], []),
            new(1, ["Second"], []),
        ], 0)));
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();

        var telemetry = await h.CreditStage().RunAsync(Credits(3), cache, h.State);

        cache["c1"].PrimaryArtists.Should().Equal("First");
        cache["c2"].PrimaryArtists.Should().Equal("Second");
        cache["c3"].PrimaryArtists.Should().Equal("Third");
        cache.Should().HaveCount(3);
        telemetry.ItemsResolved.Should().Be(3);
        h.AllOutput.Should().NotContain("Unknown");
    }

    [Fact]
    public async Task OmittedId_WarnsWithSanitizedKey_AndKeyStaysUncached()
    {
        using var h = new StageHarness(llm => llm.CreditBatchSize = 2);
        h.OnCredits((_, _) => Task.FromResult(new LlmBatchResult<CreditBatchResultItem>([new(0, ["A"], [])], 0)));
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();
        List<CreditWorkItem> work = [new("c1", "Raw 1"), new("evil\u001b[31m‮key", "Raw 2")];

        var telemetry = await h.CreditStage().RunAsync(work, cache, h.State);

        cache.Keys.Should().Equal("c1");
        UpsertArg(h, 0).Select(d => d.CreditKey).Should().Equal("c1");
        h.StdoutLines.Should().ContainSingle(l => l.StartsWith("[WRN]"))
            .Which.Should().Be("[WRN] Stage 1A (credits) batch 1/1: no LLM result for 1 of 2 credits; left unresolved: evilkey");
        telemetry.ItemsResolved.Should().Be(1);
        telemetry.Requests.Should().Be(1);
    }

    [Fact]
    public async Task AllIdsOmitted_DoesNotPersist_ButCountsSuccessfulRequest()
    {
        using var h = new StageHarness();
        h.OnCredits((_, _) => Task.FromResult(new LlmBatchResult<CreditBatchResultItem>([], 2)));
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();

        var telemetry = await h.CreditStage().RunAsync(Credits(2), cache, h.State);

        await h.Store.DidNotReceiveWithAnyArgs().UpsertCreditDecompositionsAsync(default!, default);
        cache.Should().BeEmpty();
        telemetry.Requests.Should().Be(1);
        telemetry.Retries.Should().Be(2);
        telemetry.ItemsResolved.Should().Be(0);
        h.State.ConsecutiveFailures.Should().Be(0);
    }

    [Fact]
    public async Task EmptyUncached_MakesNoGatewayCall_AndReportsCachedCount()
    {
        using var h = new StageHarness();
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();
        cache["x"] = new CreditDecomposition("x", "X", [], []);
        cache["y"] = new CreditDecomposition("y", "Y", [], []);

        var telemetry = await h.CreditStage().RunAsync([], cache, h.State);

        h.Gateway.ReceivedCalls().Should().BeEmpty();
        h.Store.ReceivedCalls().Should().BeEmpty();
        h.StdoutLines.Should().Equal("[INF] Stage 1A: nothing to resolve (all 2 credits cached)");
        telemetry.Requests.Should().Be(0);
        telemetry.TotalBatches.Should().Be(0);
    }

    [Fact]
    public async Task HaltedByShutdownOnEntry_SkipsWithReason_AndMakesNoCalls()
    {
        using var h = new StageHarness();
        await h.Shutdown.CancelAsync();

        var telemetry = await h.CreditStage().RunAsync(Credits(3), new ConcurrentDictionary<string, CreditDecomposition>(), h.State);

        h.Gateway.ReceivedCalls().Should().BeEmpty();
        h.StdoutLines.Should().Equal("[INF] Stage 1A (credits) skipped: cancelled by user");
        telemetry.Requests.Should().Be(0);
        telemetry.TotalBatches.Should().Be(2);
    }

    [Fact]
    public async Task FailureIsolation_MiddleBatchFails_OthersPersist_ErrorLineIsSanitized_InnerNeverLeaks()
    {
        using var h = new StageHarness(llm => llm.CreditBatchSize = 2);
        h.OnCredits((items, _) => items[0].RawCredit == "Raw 3"
            ? Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException(
                "upstream \u001b[31mboom\u001b[0m ‮gnol", isTransient: true, retryCount: 3, httpStatusCode: 503,
                innerException: new Exception("SENTINEL-INNER")))
            : StageHarness.EchoCredits(items));
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();

        var telemetry = await h.CreditStage().RunAsync(Credits(6), cache, h.State);

        cache.Keys.Should().BeEquivalentTo(["c1", "c2", "c5", "c6"]);
        await h.Store.Received(2).UpsertCreditDecompositionsAsync(Arg.Any<IReadOnlyCollection<CreditDecomposition>>(), CancellationToken.None);
        h.StderrLines.Should().Equal(
            "[ERR] Stage 1A (credits) batch 2/3 failed (HTTP 503, transient=true, retries=3): upstream boom gnol. Affected credits: c3, c4");
        h.AllOutput.Should().NotContain("SENTINEL-INNER").And.NotContain("\u001b").And.NotContain("‮");
        telemetry.FailedBatches.Should().Be(1);
        telemetry.Requests.Should().Be(3);
        telemetry.Retries.Should().Be(3);
        telemetry.CompletedBatches.Should().Be(3);
        h.State.ConsecutiveFailures.Should().Be(0);
    }

    [Fact]
    public async Task Failure_NullStatusPrintsNotApplicable()
    {
        using var h = new StageHarness();
        h.OnCredits((_, _) => throw new LlmBatchException("bad", isTransient: false, retryCount: 0));

        await h.CreditStage().RunAsync(Credits(1), new ConcurrentDictionary<string, CreditDecomposition>(), h.State);

        h.StderrLines.Should().Equal(
            "[ERR] Stage 1A (credits) batch 1/1 failed (HTTP n/a, transient=false, retries=0): bad. Affected credits: c1");
        h.State.ConsecutiveFailures.Should().Be(1);
    }

    [Fact]
    public async Task CircuitBreaker_TwoConsecutiveFailures_TripsOnce_AndThirdBatchNeverStarts()
    {
        using var h = new StageHarness(llm =>
        {
            llm.CreditBatchSize = 1;
            llm.MaxConcurrency = 1;
            llm.MaxConsecutiveBatchFailures = 2;
        });
        h.OnCredits((_, _) => Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException("down", true, 1, 500)));

        var telemetry = await h.CreditStage().RunAsync(Credits(3), new ConcurrentDictionary<string, CreditDecomposition>(), h.State);

        h.GatewayBatches<CreditBatchItem>(Method).Should().HaveCount(2);
        h.StderrLines.Where(l => l.StartsWith("[CRT]")).Should().Equal(
            "[CRT] Circuit breaker tripped after 2 consecutive failed batches (threshold 2); no further batches will be started.");
        h.StderrLines.Count(l => l.StartsWith("[ERR]")).Should().Be(2);
        h.State.IsCircuitBreakerTripped.Should().BeTrue();
        telemetry.FailedBatches.Should().Be(2);
    }

    [Fact]
    public async Task CircuitBreaker_FailSuccessFail_NeverTrips()
    {
        using var h = new StageHarness(llm =>
        {
            llm.CreditBatchSize = 1;
            llm.MaxConsecutiveBatchFailures = 2;
        });
        h.OnCredits((items, _) => items[0].RawCredit == "Raw 2"
            ? StageHarness.EchoCredits(items)
            : Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new LlmBatchException("x", true, 0)));

        var telemetry = await h.CreditStage().RunAsync(Credits(3), new ConcurrentDictionary<string, CreditDecomposition>(), h.State);

        h.GatewayBatches<CreditBatchItem>(Method).Should().HaveCount(3);
        h.State.IsCircuitBreakerTripped.Should().BeFalse();
        h.AllOutput.Should().NotContain("Circuit breaker");
        telemetry.FailedBatches.Should().Be(2);
    }

    [Fact]
    public async Task Cancellation_GatewayObservesShutdown_NoFailureNoErrorNoPersist()
    {
        using var h = new StageHarness();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.OnCredits(async (_, ct) =>
        {
            var pending = new TaskCompletionSource<LlmBatchResult<CreditBatchResultItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration = ct.Register(() => pending.TrySetCanceled(ct));
            started.SetResult();
            return await pending.Task;
        });
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();

        var run = h.CreditStage().RunAsync(Credits(4), cache, h.State);
        await started.Task;
        await h.Shutdown.CancelAsync();
        var telemetry = await run;

        h.GatewayBatches<CreditBatchItem>(Method).Should().HaveCount(1);
        h.Store.ReceivedCalls().Should().BeEmpty();
        h.Stderr.ToString().Should().BeEmpty();
        h.State.ConsecutiveFailures.Should().Be(0);
        telemetry.Requests.Should().Be(0);
        telemetry.CompletedBatches.Should().Be(0);
        cache.Should().BeEmpty();
    }

    [Fact]
    public async Task Cancellation_SuccessReleasedAfterShutdown_StillPersistsWithNone()
    {
        using var h = new StageHarness();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.OnCredits(async (items, _) =>
        {
            started.SetResult();
            await release.Task;
            return await StageHarness.EchoCredits(items);
        });
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();

        var run = h.CreditStage().RunAsync(Credits(4), cache, h.State);
        await started.Task;
        await h.Shutdown.CancelAsync();
        release.SetResult();
        var telemetry = await run;

        h.GatewayBatches<CreditBatchItem>(Method).Should().HaveCount(1);
        await h.Store.Received(1).UpsertCreditDecompositionsAsync(Arg.Any<IReadOnlyCollection<CreditDecomposition>>(), CancellationToken.None);
        cache.Keys.Should().BeEquivalentTo(["c1", "c2"]);
        telemetry.ItemsResolved.Should().Be(2);
    }

    [Fact]
    public async Task Cancellation_OceWithUncancelledTokenPropagates()
    {
        using var h = new StageHarness();
        h.OnCredits((_, _) => Task.FromException<LlmBatchResult<CreditBatchResultItem>>(new OperationCanceledException("unexpected")));

        var act = () => h.CreditStage().RunAsync(Credits(1), new ConcurrentDictionary<string, CreditDecomposition>(), h.State);

        await act.Should().ThrowAsync<OperationCanceledException>().WithMessage("unexpected");
        h.Store.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Concurrency_MaxTwoInFlight_CacheStaysConsistent()
    {
        using var h = new StageHarness(llm =>
        {
            llm.CreditBatchSize = 1;
            llm.MaxConcurrency = 2;
        });
        var inFlight = 0;
        var peak = 0;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.OnCredits(async (items, _) =>
        {
            var now = Interlocked.Increment(ref inFlight);
            InterlockedMax(ref peak, now);
            if (now == 2)
            {
                gate.TrySetResult();
            }

            await gate.Task;
            Interlocked.Decrement(ref inFlight);
            return await StageHarness.EchoCredits(items);
        });
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();

        var telemetry = await h.CreditStage().RunAsync(Credits(8), cache, h.State);

        peak.Should().Be(2);
        cache.Should().HaveCount(8);
        cache.Select(p => p.Value.PrimaryArtists.Single()).Should().BeEquivalentTo(Credits(8).Select(c => "P:" + c.RawCredit));
        telemetry.ItemsResolved.Should().Be(8);
        telemetry.CompletedBatches.Should().Be(8);
    }

    [Fact]
    public async Task Progress_PrintsEveryNBatchesAndOnTheLast()
    {
        using var h = new StageHarness(llm => llm.CreditBatchSize = 1, reportEveryNBatches: 2);
        h.OnCredits((items, _) => StageHarness.EchoCredits(items));
        var cache = new ConcurrentDictionary<string, CreditDecomposition>();
        cache["cached"] = new CreditDecomposition("cached", "Cached", [], []);

        await h.CreditStage().RunAsync(Credits(5), cache, h.State);

        var progress = h.StdoutLines.Where(l => l.StartsWith("[INF] Stage 1A (credits) batch ")).ToList();
        progress.Should().HaveCount(3);
        progress[0].Should().StartWith("[INF] Stage 1A (credits) batch 2/5 | resolved 2 (cached 1)");
        progress[1].Should().StartWith("[INF] Stage 1A (credits) batch 4/5 | resolved 4 (cached 1)");
        progress[2].Should().StartWith("[INF] Stage 1A (credits) batch 5/5 | resolved 5 (cached 1)");
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while (value > (current = Volatile.Read(ref target)) && Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }
}
