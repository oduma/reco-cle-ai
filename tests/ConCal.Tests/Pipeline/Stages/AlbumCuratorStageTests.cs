using System.Collections.Concurrent;
using ConCal.Abstractions;
using ConCal.Domain;
using ConCal.Pipeline.Planning;
using ConCal.Tests.Pipeline.Stages.TestSupport;

namespace ConCal.Tests.Pipeline.Stages;

public sealed class AlbumCuratorStageTests
{
    private const string Method = nameof(IConCalLlmGateway.ExtractAlbumCuratorsAsync);

    private static List<AlbumWorkItem> Albums(int count) =>
        [.. Enumerable.Range(1, count).Select(i => new AlbumWorkItem($"a{i}", $"Album {i}"))];

    [Fact]
    public async Task Success_SplitsAtBatchSize_PersistsBeforeCaching_WithNone()
    {
        using var h = new StageHarness(llm => llm.AlbumBatchSize = 2);
        h.OnAlbums((items, _) => StageHarness.EchoAlbums(items, retryCount: 2));
        var cache = new ConcurrentDictionary<string, AlbumCuratorResult>();
        var cachedDuringUpsert = new List<bool>();
        h.Store.UpsertAlbumCuratorsAsync(default!, default).ReturnsForAnyArgs(ci =>
        {
            var results = ci.ArgAt<IReadOnlyCollection<AlbumCuratorResult>>(0);
            cachedDuringUpsert.AddRange(results.Select(r => cache.ContainsKey(r.AlbumKey)));
            return Task.CompletedTask;
        });

        var telemetry = await h.AlbumStage().RunAsync(Albums(3), cache, h.State);

        var batches = h.GatewayBatches<AlbumBatchItem>(Method);
        batches.Select(b => b.Select(i => (i.Id, i.RawAlbum)).ToList()).Should().BeEquivalentTo(
            new[] { new[] { (0, "Album 1"), (1, "Album 2") }, new[] { (0, "Album 3") } },
            o => o.WithStrictOrdering());
        await h.Store.Received(2).UpsertAlbumCuratorsAsync(Arg.Any<IReadOnlyCollection<AlbumCuratorResult>>(), CancellationToken.None);
        cachedDuringUpsert.Should().Equal(false, false, false);
        cache["a1"].Should().BeEquivalentTo(new { AlbumKey = "a1", RawAlbum = "Album 1", Curators = new[] { "C:Album 1" } });
        cache.Keys.Should().BeEquivalentTo(["a1", "a2", "a3"]);
        telemetry.Requests.Should().Be(2);
        telemetry.Retries.Should().Be(4);
        telemetry.ItemsResolved.Should().Be(3);
        telemetry.ItemsTotal.Should().Be(3);
    }

    [Fact]
    public async Task OutOfOrderUnknownDuplicateAndOmittedIds()
    {
        using var h = new StageHarness(llm => llm.AlbumBatchSize = 3);
        h.OnAlbums((_, _) => Task.FromResult(new LlmBatchResult<AlbumBatchResultItem>(
        [
            new(7, ["Ghost"]),
            new(2, ["Third"]),
            new(0, ["First"]),
            new(0, ["Dup"]),
        ], 0)));
        var cache = new ConcurrentDictionary<string, AlbumCuratorResult>();

        var telemetry = await h.AlbumStage().RunAsync(Albums(3), cache, h.State);

        cache["a1"].Curators.Should().Equal("First");
        cache["a3"].Curators.Should().Equal("Third");
        cache.Should().NotContainKey("a2");
        h.StdoutLines.Should().ContainSingle(l => l.StartsWith("[WRN]"))
            .Which.Should().Be("[WRN] Stage 1B (albums) batch 1/1: no LLM result for 1 of 3 albums; left unresolved: a2");
        telemetry.ItemsResolved.Should().Be(2);
    }

    [Fact]
    public async Task AllOmitted_NoPersist()
    {
        using var h = new StageHarness();
        h.OnAlbums((_, _) => Task.FromResult(new LlmBatchResult<AlbumBatchResultItem>([], 0)));
        var cache = new ConcurrentDictionary<string, AlbumCuratorResult>();

        await h.AlbumStage().RunAsync(Albums(1), cache, h.State);

        await h.Store.DidNotReceiveWithAnyArgs().UpsertAlbumCuratorsAsync(default!, default);
        cache.Should().BeEmpty();
    }

    [Fact]
    public async Task EmptyUncached_NoGatewayCall()
    {
        using var h = new StageHarness();
        var cache = new ConcurrentDictionary<string, AlbumCuratorResult>();
        cache["x"] = new AlbumCuratorResult("x", "X", []);

        var telemetry = await h.AlbumStage().RunAsync([], cache, h.State);

        h.Gateway.ReceivedCalls().Should().BeEmpty();
        h.StdoutLines.Should().Equal("[INF] Stage 1B: nothing to resolve (all 1 albums cached)");
        telemetry.Requests.Should().Be(0);
    }

    [Fact]
    public async Task HaltedByCircuitBreakerOnEntry_SkipsWithReason_ZeroGatewayCalls()
    {
        using var h = new StageHarness(llm => llm.MaxConsecutiveBatchFailures = 1);
        h.State.RecordBatchFailure();

        var telemetry = await h.AlbumStage().RunAsync(Albums(2), new ConcurrentDictionary<string, AlbumCuratorResult>(), h.State);

        h.Gateway.ReceivedCalls().Should().BeEmpty();
        h.StdoutLines.Should().Equal("[INF] Stage 1B (albums) skipped: halted by circuit breaker");
        telemetry.Requests.Should().Be(0);
    }

    [Fact]
    public async Task FailureIsolation_ErrorLineAndBreaker()
    {
        using var h = new StageHarness(llm =>
        {
            llm.AlbumBatchSize = 1;
            llm.MaxConsecutiveBatchFailures = 2;
        });
        h.OnAlbums((items, _) => items[0].RawAlbum == "Album 1"
            ? StageHarness.EchoAlbums(items)
            : Task.FromException<LlmBatchResult<AlbumBatchResultItem>>(
                new LlmBatchException("quota", true, 4, 429, new Exception("SENTINEL-INNER"))));
        var cache = new ConcurrentDictionary<string, AlbumCuratorResult>();

        var telemetry = await h.AlbumStage().RunAsync(Albums(4), cache, h.State);

        cache.Keys.Should().Equal("a1");
        h.StderrLines.Should().Equal(
            "[ERR] Stage 1B (albums) batch 2/4 failed (HTTP 429, transient=true, retries=4): quota. Affected albums: a2",
            "[ERR] Stage 1B (albums) batch 3/4 failed (HTTP 429, transient=true, retries=4): quota. Affected albums: a3",
            "[CRT] Circuit breaker tripped after 2 consecutive failed batches (threshold 2); no further batches will be started.");
        h.AllOutput.Should().NotContain("SENTINEL-INNER");
        h.GatewayBatches<AlbumBatchItem>(Method).Should().HaveCount(3);
        telemetry.FailedBatches.Should().Be(2);
    }

    [Fact]
    public async Task Cancellation_NoFailureNoPersist()
    {
        using var h = new StageHarness();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.OnAlbums(async (_, ct) =>
        {
            started.SetResult();
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException("unreachable");
        });

        var run = h.AlbumStage().RunAsync(Albums(3), new ConcurrentDictionary<string, AlbumCuratorResult>(), h.State);
        await started.Task;
        await h.Shutdown.CancelAsync();
        var telemetry = await run;

        h.Store.ReceivedCalls().Should().BeEmpty();
        h.Stderr.ToString().Should().BeEmpty();
        telemetry.Requests.Should().Be(0);
        h.State.ConsecutiveFailures.Should().Be(0);
    }

    [Fact]
    public async Task Cancellation_OceWithUncancelledTokenPropagates()
    {
        using var h = new StageHarness();
        h.OnAlbums((_, _) => throw new OperationCanceledException());

        var act = () => h.AlbumStage().RunAsync(Albums(1), new ConcurrentDictionary<string, AlbumCuratorResult>(), h.State);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
