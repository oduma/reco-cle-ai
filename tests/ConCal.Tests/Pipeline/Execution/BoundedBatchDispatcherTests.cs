using ConCal.Pipeline.Execution;

namespace ConCal.Tests.Pipeline.Execution;

/// <summary>
/// Deterministic dispatcher tests: each batch signals a per-batch "started" TCS and then parks on a
/// per-batch "gate" TCS, so the test decides exactly when every batch finishes. No timing sleeps.
/// </summary>
public sealed class BoundedBatchDispatcherTests
{
    private sealed class GatedBatches
    {
        private readonly object _sync = new();
        private readonly List<(string Batch, int Number)> _startOrder = [];
        private int _inFlight;
        private int _peak;

        public GatedBatches(int count)
        {
            Batches = Enumerable.Range(1, count).Select(i => $"batch-{i}").ToArray();
            Started = Batches.Select(_ => NewTcs()).ToArray();
            Gates = Batches.Select(_ => NewTcs()).ToArray();
            Completed = Batches.Select(_ => NewTcs()).ToArray();
        }

        public string[] Batches { get; }

        public TaskCompletionSource[] Started { get; }

        public TaskCompletionSource[] Gates { get; }

        public TaskCompletionSource[] Completed { get; }

        public Exception? FailWith { get; init; }

        public int FailingIndex { get; init; } = -1;

        public int Peak => Volatile.Read(ref _peak);

        public IReadOnlyList<(string Batch, int Number)> StartOrder
        {
            get
            {
                lock (_sync)
                {
                    return [.. _startOrder];
                }
            }
        }

        public async Task Process(string batch, int number)
        {
            var index = Array.IndexOf(Batches, batch);
            var now = Interlocked.Increment(ref _inFlight);
            lock (_sync)
            {
                _startOrder.Add((batch, number));
                _peak = Math.Max(_peak, now);
            }

            Started[index].SetResult();
            try
            {
                await Gates[index].Task;
                if (index == FailingIndex)
                {
                    throw FailWith!;
                }

                Completed[index].SetResult();
            }
            finally
            {
                Interlocked.Decrement(ref _inFlight);
            }
        }

        public void ReleaseAll()
        {
            foreach (var gate in Gates)
            {
                gate.TrySetResult();
            }
        }

        private static TaskCompletionSource NewTcs() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    [Fact]
    public async Task EmptyInput_CompletesImmediately_WithoutCallingProcess()
    {
        var calls = 0;

        await BoundedBatchDispatcher.RunAsync(
            Array.Empty<string>(), 2, CancellationToken.None, (_, _) => { calls++; return Task.CompletedTask; });

        calls.Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task MaxConcurrencyBelowOne_Throws(int maxConcurrency)
    {
        var act = () => BoundedBatchDispatcher.RunAsync(
            new[] { "x" }, maxConcurrency, CancellationToken.None, (_, _) => Task.CompletedTask);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maxConcurrency");
    }

    [Fact]
    public async Task NeverExceedsMaxConcurrency_AndNumbersBatchesOneBasedInStartOrder()
    {
        var gated = new GatedBatches(5);

        var run = BoundedBatchDispatcher.RunAsync(gated.Batches, 2, CancellationToken.None, gated.Process);

        await Task.WhenAll(gated.Started[0].Task, gated.Started[1].Task);
        gated.Started[2].Task.IsCompleted.Should().BeFalse("only two slots exist");

        for (var i = 0; i < 3; i++)
        {
            gated.Gates[i].SetResult();
            await gated.Started[i + 2].Task;
            gated.Peak.Should().Be(2);
        }

        gated.Gates[3].SetResult();
        gated.Gates[4].SetResult();
        await run;

        gated.Peak.Should().Be(2);
        gated.StartOrder.Should().Equal(
            ("batch-1", 1), ("batch-2", 2), ("batch-3", 3), ("batch-4", 4), ("batch-5", 5));
        gated.Completed.Should().OnlyContain(c => c.Task.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task TokenCancelledBeforeStart_RunsZeroBatches()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var gated = new GatedBatches(3);

        await BoundedBatchDispatcher.RunAsync(gated.Batches, 2, cts.Token, gated.Process);

        gated.StartOrder.Should().BeEmpty();
    }

    [Fact]
    public async Task CancelMidRun_StartsNoNewBatch_LetsInFlightFinish_AndReturnsNormally()
    {
        using var cts = new CancellationTokenSource();
        var gated = new GatedBatches(5);

        var run = BoundedBatchDispatcher.RunAsync(gated.Batches, 2, cts.Token, gated.Process);
        await Task.WhenAll(gated.Started[0].Task, gated.Started[1].Task);

        await cts.CancelAsync();
        run.IsCompleted.Should().BeFalse("in-flight batches are still gated");

        gated.Gates[0].SetResult();
        gated.Gates[1].SetResult();
        await run;

        gated.StartOrder.Select(s => s.Number).Should().Equal(1, 2);
        gated.Completed[0].Task.IsCompletedSuccessfully.Should().BeTrue();
        gated.Completed[1].Task.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task CancelledBetweenBatches_StopsBeforeNextStart()
    {
        using var cts = new CancellationTokenSource();
        var numbers = new List<int>();

        await BoundedBatchDispatcher.RunAsync(new[] { "a", "b", "c" }, 1, cts.Token, (_, number) =>
        {
            numbers.Add(number);
            cts.Cancel();
            return Task.CompletedTask;
        });

        numbers.Should().Equal(1);
    }

    [Fact]
    public async Task BatchException_PropagatesAfterOtherInFlightBatchesFinish()
    {
        var failure = new InvalidOperationException("db write failed");
        var gated = new GatedBatches(3) { FailingIndex = 1, FailWith = failure };

        var run = BoundedBatchDispatcher.RunAsync(gated.Batches, 3, CancellationToken.None, gated.Process);
        await Task.WhenAll(gated.Started.Select(s => s.Task));

        gated.Gates[1].SetResult();
        run.IsCompleted.Should().BeFalse("batches 1 and 3 are still in flight");

        gated.Gates[0].SetResult();
        gated.Gates[2].SetResult();
        var act = () => run;

        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(failure);
        gated.Completed[0].Task.IsCompletedSuccessfully.Should().BeTrue();
        gated.Completed[2].Task.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task SynchronousThrowFromProcess_StillPropagatesAndReleasesSlot()
    {
        var numbers = new List<int>();

        var act = () => BoundedBatchDispatcher.RunAsync(new[] { "a", "b" }, 1, CancellationToken.None, (_, n) =>
        {
            numbers.Add(n);
            return n == 1 ? throw new IOException("disk") : Task.CompletedTask;
        });

        await act.Should().ThrowAsync<IOException>();
        numbers.Should().Equal(1, 2);
    }
}
