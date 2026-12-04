using Polly;
using Polly.Retry;
using Polly.Timeout;

namespace ConCal.Tests.Llm.TestSupport;

/// <summary>Proves the hand-rolled fake clock is correct before any resilience test relies on it.</summary>
public class ManualTimeProviderTests
{
    private static readonly DateTimeOffset Start = ManualTimeProvider.DefaultStart;

    [Fact]
    public void Clock_StartsAtStart_AndOnlyMovesOnAdvance()
    {
        var clock = new ManualTimeProvider();

        clock.GetUtcNow().Should().Be(Start);
        clock.LocalTimeZone.Should().Be(TimeZoneInfo.Utc);
        clock.Advance(TimeSpan.FromSeconds(3));

        clock.GetUtcNow().Should().Be(Start.AddSeconds(3));
        clock.GetElapsedTime(Start.UtcTicks, clock.GetTimestamp()).Should().Be(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void Clock_CustomStart_IsHonoured()
    {
        var start = new DateTimeOffset(2030, 5, 6, 7, 8, 9, TimeSpan.Zero);

        new ManualTimeProvider(start).GetUtcNow().Should().Be(start);
    }

    [Fact]
    public void Advance_Negative_Throws()
    {
        var act = () => new ManualTimeProvider().Advance(TimeSpan.FromTicks(-1));

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(-2, -1)]
    [InlineData(1, -2)]
    public void CreateTimer_NegativeTimes_Throw(int dueMs, int periodMs)
    {
        var clock = new ManualTimeProvider();

        var act = () => clock.CreateTimer(_ => { }, null, TimeSpan.FromMilliseconds(dueMs), TimeSpan.FromMilliseconds(periodMs));

        act.Should().Throw<ArgumentOutOfRangeException>();
        clock.CreatedTimerCount.Should().Be(0);
    }

    [Fact]
    public void OneShotTimer_FiresOnceAtDueTime_WithClockAtDueTime()
    {
        var clock = new ManualTimeProvider();
        var fired = new List<(object? State, DateTimeOffset At)>();
        using var timer = clock.CreateTimer(s => fired.Add((s, clock.GetUtcNow())), "state", TimeSpan.FromSeconds(5), Timeout.InfiniteTimeSpan);

        clock.ActiveTimerCount.Should().Be(1);
        clock.PendingDueIn.Should().Equal(TimeSpan.FromSeconds(5));
        clock.Advance(TimeSpan.FromSeconds(4.999));
        fired.Should().BeEmpty();

        clock.Advance(TimeSpan.FromSeconds(10));

        fired.Should().Equal(("state", Start.AddSeconds(5)));
        clock.GetUtcNow().Should().Be(Start.AddSeconds(14.999));
        clock.ActiveTimerCount.Should().Be(0);
        clock.CreatedTimerCount.Should().Be(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PeriodZeroOrInfinite_IsOneShot(int periodMs)
    {
        var clock = new ManualTimeProvider();
        var count = 0;
        using var timer = clock.CreateTimer(_ => count++, null, TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(periodMs));

        clock.Advance(TimeSpan.FromSeconds(10));

        count.Should().Be(1);
    }

    [Fact]
    public void PeriodicTimer_FiresAtEveryPeriod_WithinOneAdvance()
    {
        var clock = new ManualTimeProvider();
        var fired = new List<DateTimeOffset>();
        using var timer = clock.CreateTimer(_ => fired.Add(clock.GetUtcNow()), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2));

        clock.Advance(TimeSpan.FromSeconds(6));

        fired.Should().Equal(Start.AddSeconds(1), Start.AddSeconds(3), Start.AddSeconds(5));
        clock.PendingDueIn.Should().Equal(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Timers_FireInDueOrder_TiesInSchedulingOrder()
    {
        var clock = new ManualTimeProvider();
        var order = new List<string>();
        using var c = clock.CreateTimer(_ => order.Add("c@3"), null, TimeSpan.FromSeconds(3), Timeout.InfiniteTimeSpan);
        using var a = clock.CreateTimer(_ => order.Add("a@1"), null, TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);
        using var b1 = clock.CreateTimer(_ => order.Add("b1@2"), null, TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);
        using var b2 = clock.CreateTimer(_ => order.Add("b2@2"), null, TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);

        clock.PendingDueIn.Should().Equal(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(3));
        clock.Advance(TimeSpan.FromSeconds(3));

        order.Should().Equal("a@1", "b1@2", "b2@2", "c@3");
    }

    [Fact]
    public void TimerCreatedByCallback_DuringAdvance_FiresInSameAdvance_WhenDue()
    {
        var clock = new ManualTimeProvider();
        var fired = new List<(string Name, DateTimeOffset At)>();
        ITimer? inner = null;
        using var outer = clock.CreateTimer(
            _ =>
            {
                fired.Add(("outer", clock.GetUtcNow()));
                inner = clock.CreateTimer(_ => fired.Add(("inner", clock.GetUtcNow())), null, TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);
            },
            null,
            TimeSpan.FromSeconds(1),
            Timeout.InfiniteTimeSpan);
        using var late = clock.CreateTimer(_ => fired.Add(("late", clock.GetUtcNow())), null, TimeSpan.FromSeconds(4), Timeout.InfiniteTimeSpan);

        clock.Advance(TimeSpan.FromSeconds(5));

        fired.Should().Equal(("outer", Start.AddSeconds(1)), ("inner", Start.AddSeconds(3)), ("late", Start.AddSeconds(4)));
        inner!.Dispose();
    }

    [Fact]
    public void TimerChangedByCallback_DuringAdvance_IsRescheduled()
    {
        var clock = new ManualTimeProvider();
        var fired = new List<DateTimeOffset>();
        ITimer timer = null!;
        timer = clock.CreateTimer(
            _ =>
            {
                fired.Add(clock.GetUtcNow());
                if (fired.Count < 3)
                {
                    timer.Change(TimeSpan.FromSeconds(10), Timeout.InfiniteTimeSpan);
                }
            },
            null,
            TimeSpan.FromSeconds(1),
            Timeout.InfiniteTimeSpan);

        clock.Advance(TimeSpan.FromSeconds(30));

        fired.Should().Equal(Start.AddSeconds(1), Start.AddSeconds(11), Start.AddSeconds(21));
        timer.Dispose();
    }

    [Fact]
    public void Change_RearmsAndDisarms_AndReturnsFalseAfterDispose()
    {
        var clock = new ManualTimeProvider();
        var count = 0;
        var timer = clock.CreateTimer(_ => count++, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        clock.ActiveTimerCount.Should().Be(0);

        timer.Change(TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan).Should().BeTrue();
        clock.PendingDueIn.Should().Equal(TimeSpan.FromSeconds(2));
        timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan).Should().BeTrue();
        clock.Advance(TimeSpan.FromSeconds(5));
        count.Should().Be(0);

        timer.Dispose();
        timer.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan).Should().BeFalse();
        clock.Advance(TimeSpan.FromSeconds(5));
        count.Should().Be(0);
    }

    [Fact]
    public async Task DisposeAsync_PreventsFiring()
    {
        var clock = new ManualTimeProvider();
        var count = 0;
        var timer = clock.CreateTimer(_ => count++, null, TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);

        await timer.DisposeAsync();
        clock.Advance(TimeSpan.FromSeconds(5));

        count.Should().Be(0);
        clock.ActiveTimerCount.Should().Be(0);
    }

    [Fact]
    public void ZeroDueTimer_FiresOnAdvanceZero()
    {
        var clock = new ManualTimeProvider();
        var count = 0;
        using var timer = clock.CreateTimer(_ => count++, null, TimeSpan.Zero, Timeout.InfiniteTimeSpan);

        count.Should().Be(0);
        clock.Advance(TimeSpan.Zero);

        count.Should().Be(1);
        clock.GetUtcNow().Should().Be(Start);
    }

    [Fact]
    public async Task TaskDelay_WithProvider_CompletesOnlyWhenAdvanced()
    {
        var clock = new ManualTimeProvider();

        var delay = Task.Delay(TimeSpan.FromSeconds(30), clock, CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(29));
        delay.IsCompleted.Should().BeFalse();
        clock.Advance(TimeSpan.FromSeconds(1));

        await delay.WaitAsync(ManualTimeProvider.DefaultSafetyCap);
        delay.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public async Task TaskDelay_WithProvider_Cancelled_DisposesItsTimer()
    {
        var clock = new ManualTimeProvider();
        using var cts = new CancellationTokenSource();
        var delay = Task.Delay(TimeSpan.FromSeconds(30), clock, cts.Token);
        clock.ActiveTimerCount.Should().Be(1);

        await cts.CancelAsync();

        await delay.Invoking(d => d).Should().ThrowAsync<TaskCanceledException>();
        clock.ActiveTimerCount.Should().Be(0);
    }

    [Fact]
    public async Task CancellationTokenSource_WithProvider_CancelsWhenAdvanced_AndCancelAfterRearms()
    {
        var clock = new ManualTimeProvider();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10), clock);
        clock.Advance(TimeSpan.FromSeconds(5));
        cts.CancelAfter(TimeSpan.FromSeconds(10));

        clock.Advance(TimeSpan.FromSeconds(9));
        cts.IsCancellationRequested.Should().BeFalse();
        clock.Advance(TimeSpan.FromSeconds(1));

        await clock.WaitUntilAsync(() => cts.IsCancellationRequested, "cancellation");
        cts.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public async Task PollyRetry_UsesProviderForDelays()
    {
        var clock = new ManualTimeProvider();
        var attempts = new List<DateTimeOffset>();
        var pipeline = new ResiliencePipelineBuilder { TimeProvider = clock }
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 2,
                Delay = TimeSpan.FromSeconds(1),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = false,
                ShouldHandle = new PredicateBuilder().Handle<InvalidOperationException>(),
            })
            .Build();

        var run = pipeline.ExecuteAsync<int>(
            _ =>
            {
                lock (attempts)
                {
                    attempts.Add(clock.GetUtcNow());
                    return attempts.Count < 3 ? throw new InvalidOperationException() : ValueTask.FromResult(42);
                }
            },
            CancellationToken.None).AsTask();

        await clock.AdvanceWhenPendingAsync(TimeSpan.FromSeconds(1));
        await clock.AdvanceWhenPendingAsync(TimeSpan.FromSeconds(2));

        (await run.WaitAsync(ManualTimeProvider.DefaultSafetyCap)).Should().Be(42);
        attempts.Should().Equal(Start, Start.AddSeconds(1), Start.AddSeconds(3));
    }

    [Fact]
    public async Task PollyTimeout_UsesProvider()
    {
        var clock = new ManualTimeProvider();
        var pipeline = new ResiliencePipelineBuilder { TimeProvider = clock }.AddTimeout(TimeSpan.FromSeconds(5)).Build();

        var run = pipeline.ExecuteAsync(async ct => await Task.Delay(Timeout.Infinite, ct), CancellationToken.None).AsTask();
        await clock.AdvanceWhenPendingAsync(TimeSpan.FromSeconds(5));

        await run.Invoking(r => r.WaitAsync(ManualTimeProvider.DefaultSafetyCap)).Should().ThrowAsync<TimeoutRejectedException>();
        clock.GetUtcNow().Should().Be(Start.AddSeconds(5));
    }

    [Fact]
    public async Task WaitForPendingTimersAsync_CompletesWhenAnotherThreadArmsTimers()
    {
        var clock = new ManualTimeProvider();

        var creator = Task.Run(async () =>
        {
            await Task.Yield();
            clock.CreateTimer(_ => { }, null, TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);
            clock.CreateTimer(_ => { }, null, TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);
        });

        await clock.WaitForPendingTimersAsync(2);
        await creator;
        clock.ActiveTimerCount.Should().Be(2);
    }

    [Fact]
    public async Task WaitHelpers_FailLoudly_AfterSafetyCap()
    {
        var clock = new ManualTimeProvider { SafetyCap = TimeSpan.FromMilliseconds(50) };
        using var timer = clock.CreateTimer(_ => { }, null, TimeSpan.FromSeconds(7), Timeout.InfiniteTimeSpan);

        var byCount = () => clock.WaitForPendingTimersAsync(2);
        var byDue = () => clock.WaitForTimerDueInAsync(TimeSpan.FromSeconds(1));

        (await byCount.Should().ThrowAsync<TimeoutException>()).Which.Message.Should().Contain("at least 2 armed timer(s)").And.Contain("00:00:07");
        (await byDue.Should().ThrowAsync<TimeoutException>()).Which.Message.Should().Contain("an armed timer due in 00:00:01");
    }

    [Fact]
    public async Task WaitHelpers_AbortImmediately_WhenObservedTaskCompletesFirst()
    {
        var clock = new ManualTimeProvider();
        var boom = new InvalidOperationException("observed failure");

        var faulted = () => clock.AdvanceWhenPendingAsync(TimeSpan.FromSeconds(1), Task.FromException(boom));
        var succeeded = () => clock.WaitForPendingTimersAsync(1, Task.CompletedTask);

        var ex = await faulted.Should().ThrowAsync<InvalidOperationException>();
        ex.Which.Message.Should().Contain("Faulted").And.Contain("an armed timer due in 00:00:01");
        ex.Which.InnerException.Should().BeSameAs(boom);
        (await succeeded.Should().ThrowAsync<InvalidOperationException>()).Which.InnerException.Should().BeNull();
        clock.GetUtcNow().Should().Be(Start);
    }

    [Fact]
    public async Task WaitHelpers_IgnoreObservedTask_WhenConditionAlreadyHolds()
    {
        var clock = new ManualTimeProvider();
        using var timer = clock.CreateTimer(_ => { }, null, TimeSpan.FromSeconds(1), Timeout.InfiniteTimeSpan);

        await clock.AdvanceWhenPendingAsync(TimeSpan.FromSeconds(1), Task.CompletedTask);

        clock.GetUtcNow().Should().Be(Start.AddSeconds(1));
    }
}
