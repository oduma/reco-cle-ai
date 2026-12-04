using System.Diagnostics;

namespace ConCal.Tests.Llm.TestSupport;

/// <summary>
/// Hand-rolled deterministic <see cref="TimeProvider"/> (Microsoft.Extensions.TimeProvider.Testing cannot be
/// referenced: the test csproj is outside the Epic #96 footprint). Time only moves when <see cref="Advance"/> is
/// called; due timers then fire synchronously on the calling thread, in due-time order (ties in scheduling order),
/// including timers created or re-armed by callbacks during the same advance.
/// <para>
/// Works with <c>Task.Delay(TimeSpan, TimeProvider, CancellationToken)</c>,
/// <c>new CancellationTokenSource(TimeSpan, TimeProvider)</c> and Polly's
/// <c>ResiliencePipelineBuilder.TimeProvider</c> (retry delays and timeouts).
/// </para>
/// <para>
/// Synchronisation: code under test runs on other threads, so tests must only advance once the code is actually
/// waiting. Use <see cref="WaitForTimerDueInAsync"/> (preferred: matches an exact pending delay) or
/// <see cref="WaitForPendingTimersAsync"/> / <see cref="WaitUntilAsync"/>. They poll with <see cref="Task.Yield"/>
/// and fail loudly with a <see cref="TimeoutException"/> after a bounded real-time safety cap.
/// </para>
/// </summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    /// <summary>Default real-time safety cap for the wait helpers; only ever reached when a test is broken.</summary>
    public static readonly TimeSpan DefaultSafetyCap = TimeSpan.FromSeconds(10);

    public static readonly DateTimeOffset DefaultStart = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly object _gate = new();
    private readonly List<ManualTimer> _timers = [];
    private DateTimeOffset _now;
    private long _sequence;
    private int _createdTimerCount;

    public ManualTimeProvider()
        : this(DefaultStart)
    {
    }

    public ManualTimeProvider(DateTimeOffset start) => _now = start;

    /// <summary>Real-time safety cap for the wait helpers.</summary>
    public TimeSpan SafetyCap { get; init; } = DefaultSafetyCap;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <summary>Number of timers ever created through <see cref="CreateTimer"/>.</summary>
    public int CreatedTimerCount
    {
        get
        {
            lock (_gate)
            {
                return _createdTimerCount;
            }
        }
    }

    /// <summary>Number of armed (non-disposed, finite due time) timers.</summary>
    public int ActiveTimerCount
    {
        get
        {
            lock (_gate)
            {
                return _timers.Count(t => t.Due is not null);
            }
        }
    }

    /// <summary>Remaining time until each armed timer fires, earliest first.</summary>
    public IReadOnlyList<TimeSpan> PendingDueIn
    {
        get
        {
            lock (_gate)
            {
                return [.. _timers.Where(t => t.Due is not null).Select(t => t.Due!.Value - _now).Order()];
            }
        }
    }

    public override DateTimeOffset GetUtcNow()
    {
        lock (_gate)
        {
            return _now;
        }
    }

    public override long GetTimestamp() => GetUtcNow().UtcTicks;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var timer = new ManualTimer(this, callback, state);
        lock (_gate)
        {
            Schedule(timer, dueTime, period);
            _createdTimerCount++;
            _timers.Add(timer);
        }

        return timer;
    }

    /// <summary>
    /// Moves the clock forward by <paramref name="delta"/>, firing every timer that becomes due, in order. Each
    /// callback observes <see cref="GetUtcNow"/> equal to its own due time.
    /// </summary>
    public void Advance(TimeSpan delta)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delta, TimeSpan.Zero);
        DateTimeOffset target;
        lock (_gate)
        {
            target = _now + delta;
        }

        while (true)
        {
            ManualTimer? next;
            lock (_gate)
            {
                next = _timers
                    .Where(t => t.Due is { } due && due <= target)
                    .OrderBy(t => t.Due)
                    .ThenBy(t => t.Sequence)
                    .FirstOrDefault();
                if (next is null)
                {
                    _now = target;
                    return;
                }

                _now = next.Due!.Value;
                if (next.Period is { } period)
                {
                    next.Due = _now + period;
                    next.Sequence = ++_sequence;
                }
                else
                {
                    next.Due = null;
                }
            }

            next.Callback(next.State);
        }
    }

    /// <summary>Waits (real time, bounded) until at least <paramref name="count"/> timers are armed.</summary>
    public Task WaitForPendingTimersAsync(int count, Task? observed = null) =>
        WaitUntilAsync(() => ActiveTimerCount >= count, $"at least {count} armed timer(s)", observed);

    /// <summary>Waits (real time, bounded) until an armed timer is due exactly <paramref name="dueIn"/> from now.</summary>
    public Task WaitForTimerDueInAsync(TimeSpan dueIn, Task? observed = null) =>
        WaitUntilAsync(() => PendingDueIn.Contains(dueIn), $"an armed timer due in {dueIn}", observed);

    /// <summary>
    /// Polls <paramref name="condition"/> with <see cref="Task.Yield"/> until it holds. Fails loudly with a
    /// <see cref="TimeoutException"/> after <see cref="SafetyCap"/> of real time, or immediately with an
    /// <see cref="InvalidOperationException"/> (carrying the task's failure) if <paramref name="observed"/> - the code
    /// under test - completes before the condition holds, so a broken pipeline never burns the whole cap.
    /// </summary>
    public async Task WaitUntilAsync(Func<bool> condition, string description, Task? observed = null)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!condition())
        {
            if (observed is { IsCompleted: true })
            {
                throw new InvalidOperationException(
                    $"ManualTimeProvider: the observed task finished ({observed.Status}) while waiting for {description}. " +
                    $"Now={GetUtcNow():O}; pending due-in=[{string.Join(", ", PendingDueIn)}].",
                    observed.Exception?.InnerException);
            }

            if (stopwatch.Elapsed > SafetyCap)
            {
                throw new TimeoutException(
                    $"ManualTimeProvider: gave up waiting for {description} after {SafetyCap}. " +
                    $"Now={GetUtcNow():O}; pending due-in=[{string.Join(", ", PendingDueIn)}].");
            }

            await Task.Yield();
        }
    }

    /// <summary>Convenience: wait for a timer due in <paramref name="delay"/>, then advance by it.</summary>
    public async Task AdvanceWhenPendingAsync(TimeSpan delay, Task? observed = null)
    {
        await WaitForTimerDueInAsync(delay, observed);
        Advance(delay);
    }

    private void Schedule(ManualTimer timer, TimeSpan dueTime, TimeSpan period)
    {
        // Caller holds _gate.
        if ((dueTime < TimeSpan.Zero && dueTime != Timeout.InfiniteTimeSpan)
            || (period < TimeSpan.Zero && period != Timeout.InfiniteTimeSpan))
        {
            throw new ArgumentOutOfRangeException(nameof(dueTime), "Negative timer times other than Infinite are invalid.");
        }

        timer.Sequence = ++_sequence;
        timer.Due = dueTime == Timeout.InfiniteTimeSpan ? null : _now + dueTime;
        timer.Period = period == Timeout.InfiniteTimeSpan || period == TimeSpan.Zero ? null : period;
    }

    private bool Change(ManualTimer timer, TimeSpan dueTime, TimeSpan period)
    {
        lock (_gate)
        {
            if (timer.IsDisposed)
            {
                return false;
            }

            Schedule(timer, dueTime, period);
            return true;
        }
    }

    private void Remove(ManualTimer timer)
    {
        lock (_gate)
        {
            timer.IsDisposed = true;
            timer.Due = null;
            _timers.Remove(timer);
        }
    }

    private sealed class ManualTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        public TimerCallback Callback { get; } = callback;

        public object? State { get; } = state;

        public DateTimeOffset? Due { get; set; }

        public TimeSpan? Period { get; set; }

        public long Sequence { get; set; }

        public bool IsDisposed { get; set; }

        public bool Change(TimeSpan dueTime, TimeSpan period) => owner.Change(this, dueTime, period);

        public void Dispose() => owner.Remove(this);

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
