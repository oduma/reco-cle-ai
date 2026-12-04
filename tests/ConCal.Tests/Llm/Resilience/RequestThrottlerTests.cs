using ConCal.Configuration;
using ConCal.Llm.Resilience;
using ConCal.Tests.Llm.TestSupport;
using Microsoft.Extensions.Options;

namespace ConCal.Tests.Llm.Resilience;

/// <summary>Issue #120 / Epic #96 FR-7.5, AC-13: thread-safe inter-request spacing on the fake clock.</summary>
public class RequestThrottlerTests
{
    private static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(250);
    private readonly ManualTimeProvider _clock = new();
    private readonly List<DateTimeOffset> _dispatches = [];

    private DateTimeOffset Start => ManualTimeProvider.DefaultStart;

    private RequestThrottler Create(int minDelayMs = 250)
    {
        var options = new ConCalOptions();
        options.Llm.MinDelayBetweenRequestsMs = minDelayMs;
        return new RequestThrottler(Options.Create(options), _clock);
    }

    private Task Dispatch(RequestThrottler throttler, CancellationToken ct = default) => Task.Run(async () =>
    {
        await throttler.WaitAsync(ct);
        lock (_dispatches)
        {
            _dispatches.Add(_clock.GetUtcNow());
        }
    });

    private int DispatchCount
    {
        get
        {
            lock (_dispatches)
            {
                return _dispatches.Count;
            }
        }
    }

    private Task WaitForDispatches(int count, Task observed) =>
        _clock.WaitUntilAsync(() => DispatchCount >= count, $"{count} dispatch(es)", observed);

    [Fact]
    public async Task FirstCall_DoesNotWait()
    {
        var throttler = Create();

        var first = throttler.WaitAsync(CancellationToken.None);

        first.IsCompletedSuccessfully.Should().BeTrue();
        await first;
        _clock.CreatedTimerCount.Should().Be(0);
    }

    [Fact]
    public async Task SequentialCalls_AreSpacedByAtLeastMinDelay_OnlyWaitingForTheRemainder()
    {
        var throttler = Create();

        await Dispatch(throttler);
        var second = Dispatch(throttler);
        await _clock.AdvanceWhenPendingAsync(Gap);
        await second.WaitAsync(_clock.SafetyCap);

        _clock.Advance(TimeSpan.FromMilliseconds(100));
        var third = Dispatch(throttler);
        await _clock.AdvanceWhenPendingAsync(TimeSpan.FromMilliseconds(150));
        await third.WaitAsync(_clock.SafetyCap);

        _clock.Advance(TimeSpan.FromSeconds(1));
        var fourth = throttler.WaitAsync(CancellationToken.None);
        fourth.IsCompletedSuccessfully.Should().BeTrue("the window has already elapsed");
        await fourth;

        _dispatches.Should().Equal(Start, Start + Gap, Start + (2 * Gap));
    }

    [Fact]
    public async Task ConcurrentCallers_DispatchAtStrictlyIncreasingSlots_SpacedByMinDelay()
    {
        const int callers = 5;
        var throttler = Create();

        var all = Task.WhenAll(Enumerable.Range(0, callers).Select(_ => Dispatch(throttler)));
        for (var i = 1; i < callers; i++)
        {
            await WaitForDispatches(i, all);
            await _clock.AdvanceWhenPendingAsync(Gap, all);
        }

        await all.WaitAsync(_clock.SafetyCap);
        _dispatches.Should().Equal(Enumerable.Range(0, callers).Select(i => Start + (i * Gap)));
        _dispatches.Zip(_dispatches.Skip(1), (a, b) => b - a).Should().OnlyContain(d => d >= Gap);
    }

    [Fact]
    public async Task ZeroMinDelay_NeverWaits_EvenForConcurrentCallers()
    {
        var throttler = Create(minDelayMs: 0);

        for (var i = 0; i < 3; i++)
        {
            var call = throttler.WaitAsync(CancellationToken.None);
            call.IsCompletedSuccessfully.Should().BeTrue();
            await call;
        }

        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Dispatch(throttler))).WaitAsync(_clock.SafetyCap);
        _clock.CreatedTimerCount.Should().Be(0);
        _dispatches.Should().HaveCount(10).And.OnlyContain(d => d == Start);
    }

    [Fact]
    public async Task CancellationWhileWaitingForWindow_ThrowsAndReleasesLock_NextCallerProceeds()
    {
        var throttler = Create();
        using var cts = new CancellationTokenSource();
        await Dispatch(throttler);

        var cancelled = throttler.WaitAsync(cts.Token).AsTask();
        await _clock.WaitForTimerDueInAsync(Gap);
        var follower = Dispatch(throttler);
        await cts.CancelAsync();

        await cancelled.Invoking(t => t.WaitAsync(_clock.SafetyCap)).Should().ThrowAsync<OperationCanceledException>();
        await _clock.AdvanceWhenPendingAsync(Gap);
        await follower.WaitAsync(_clock.SafetyCap);

        _dispatches.Should().Equal(Start, Start + Gap);
        _clock.ActiveTimerCount.Should().Be(0);
    }

    [Fact]
    public async Task CancellationWhileQueuedBehindAnotherCaller_Throws_AndDoesNotReserveASlot()
    {
        var throttler = Create();
        using var cts = new CancellationTokenSource();
        await Dispatch(throttler);
        var holder = Dispatch(throttler);
        await _clock.WaitForTimerDueInAsync(Gap);

        var queued = throttler.WaitAsync(cts.Token).AsTask();
        await cts.CancelAsync();

        await queued.Invoking(t => t.WaitAsync(_clock.SafetyCap)).Should().ThrowAsync<OperationCanceledException>();
        _clock.Advance(Gap);
        await holder.WaitAsync(_clock.SafetyCap);
        var next = Dispatch(throttler);
        await _clock.AdvanceWhenPendingAsync(Gap);
        await next.WaitAsync(_clock.SafetyCap);

        _dispatches.Should().Equal(Start, Start + Gap, Start + (2 * Gap));
    }

    [Fact]
    public async Task PreCancelledToken_Throws_AndDoesNotReserveASlot()
    {
        var throttler = Create();
        await Dispatch(throttler);
        _clock.Advance(Gap);

        var act = async () => await throttler.WaitAsync(new CancellationToken(canceled: true));

        await act.Should().ThrowAsync<OperationCanceledException>();
        var next = throttler.WaitAsync(CancellationToken.None);
        next.IsCompletedSuccessfully.Should().BeTrue("the cancelled caller must not have reserved the next slot");
        await next;
    }
}
