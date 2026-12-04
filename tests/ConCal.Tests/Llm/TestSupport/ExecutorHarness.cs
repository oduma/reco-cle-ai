using ConCal.Configuration;
using ConCal.Llm.Parsing;
using ConCal.Llm.Resilience;
using ConCal.Llm.Transport;
using Microsoft.Extensions.Options;

namespace ConCal.Tests.Llm.TestSupport;

/// <summary>
/// Wires an <see cref="LlmResilientExecutor"/> to a <see cref="ManualTimeProvider"/>, a <see cref="FixedJitterSource"/>
/// and a real <see cref="RequestThrottler"/>. Defaults: MaxRetries 3, Initial 1s, Max 60s, no jitter, no throttle,
/// 60s per-attempt timeout.
/// </summary>
internal sealed class ExecutorHarness
{
    public const string Operation = "Credit batch";
    public const string Sentinel = "SENTINEL-SECRET-7e21-do-not-leak";

    public ExecutorHarness(Action<LlmOptions>? configure = null, double jitter = 0.5)
    {
        Options = new ConCalOptions();
        Options.Llm.Retry.MaxRetries = 3;
        Options.Llm.Retry.InitialBackoffMs = 1000;
        Options.Llm.Retry.MaxBackoffMs = 60000;
        Options.Llm.Retry.UseJitter = false;
        Options.Llm.MinDelayBetweenRequestsMs = 0;
        Options.Llm.RequestTimeoutSeconds = 60;
        configure?.Invoke(Options.Llm);

        var wrapped = Microsoft.Extensions.Options.Options.Create(Options);
        Jitter = new FixedJitterSource(jitter);
        Throttler = new RequestThrottler(wrapped, Clock);
        Executor = new LlmResilientExecutor(wrapped, Clock, Jitter, Throttler);
        Attempt = NewAttempt();
    }

    public ManualTimeProvider Clock { get; } = new();

    public ConCalOptions Options { get; }

    public FixedJitterSource Jitter { get; }

    public RequestThrottler Throttler { get; }

    public LlmResilientExecutor Executor { get; }

    public ScriptedAttempt Attempt { get; }

    public ScriptedAttempt NewAttempt() => new ScriptedAttempt().Using(Clock);

    public DateTimeOffset Start => ManualTimeProvider.DefaultStart;

    /// <summary>Starts the executor on the thread pool so the test thread stays free to drive the clock.</summary>
    public Task<(string Value, int RetryCount)> Run(CancellationToken callerToken = default) =>
        Run(Attempt, callerToken);

    public Task<(string Value, int RetryCount)> Run(ScriptedAttempt attempt, CancellationToken callerToken = default)
    {
        var run = Task.Run(() => Executor.ExecuteAsync(Operation, attempt.InvokeAsync, callerToken));
        Current = run;
        return run;
    }

    /// <summary>The most recently started run; the wait helpers abort as soon as it completes.</summary>
    public Task? Current { get; private set; }

    /// <summary>Waits until the scripted attempt has been dispatched <paramref name="count"/> times.</summary>
    public Task WaitForAttemptsAsync(int count) =>
        Clock.WaitUntilAsync(() => Attempt.Dispatches.Count >= count, $"{count} attempt dispatch(es)", Current);

    /// <summary>Waits for a timer due in <paramref name="delay"/> (aborting if the run ends first).</summary>
    public Task WaitForTimerDueInAsync(TimeSpan delay) => Clock.WaitForTimerDueInAsync(delay, Current);

    /// <summary>Waits for a timer due in <paramref name="delay"/>, then advances by it (aborting if the run ends first).</summary>
    public Task AdvanceWhenPendingAsync(TimeSpan delay) => Clock.AdvanceWhenPendingAsync(delay, Current);

    /// <summary>Awaits completion with the real-time safety cap, so a hung pipeline fails loudly.</summary>
    public Task<T> Finish<T>(Task<T> task) => task.WaitAsync(Clock.SafetyCap);

    /// <summary>
    /// Mirrors the real transport: an HTTP-status failure carries no inner exception (the SDK error echoes the
    /// response body), while a no-response network failure keeps its <see cref="HttpRequestException"/>.
    /// </summary>
    public static GeminiTransportException Http(int? status, string? retryAfter = null, string innerMessage = "inner") =>
        status is null
            ? new(null, retryAfter, new HttpRequestException(innerMessage))
            : new(status, retryAfter);

    /// <summary>Builds a fresh failure exception of the named kind (theory-friendly).</summary>
    public static Exception Failure(string kind, string innerMessage = "inner") => kind switch
    {
        "transport-network" => Http(null, innerMessage: innerMessage),
        "http-request" => new HttpRequestException(innerMessage),
        "io" => new IOException(innerMessage),
        "validation" => new LlmResponseValidationException("invalid JSON"),
        "unexpected" => new InvalidOperationException(innerMessage),
        _ => Http(int.Parse(kind, System.Globalization.CultureInfo.InvariantCulture), innerMessage: innerMessage),
    };
}

/// <summary>Scripted attempt delegate: records dispatch timestamps and tokens, then plays the next step.</summary>
internal sealed class ScriptedAttempt
{
    private readonly object _gate = new();
    private readonly Queue<Func<CancellationToken, Task<string>>> _steps = new();
    private readonly List<DateTimeOffset> _dispatches = [];
    private readonly List<CancellationToken> _tokens = [];
    private readonly List<Exception> _thrown = [];
    private ManualTimeProvider? _clock;

    public IReadOnlyList<DateTimeOffset> Dispatches
    {
        get
        {
            lock (_gate)
            {
                return [.. _dispatches];
            }
        }
    }

    public IReadOnlyList<CancellationToken> Tokens
    {
        get
        {
            lock (_gate)
            {
                return [.. _tokens];
            }
        }
    }

    public IReadOnlyList<Exception> Thrown
    {
        get
        {
            lock (_gate)
            {
                return [.. _thrown];
            }
        }
    }

    public ScriptedAttempt Using(ManualTimeProvider clock)
    {
        _clock = clock;
        return this;
    }

    public ScriptedAttempt Fail(Exception ex) => Add(_ =>
    {
        lock (_gate)
        {
            _thrown.Add(ex);
        }

        return Task.FromException<string>(ex);
    });

    public ScriptedAttempt Fail(int count, Func<Exception> factory)
    {
        for (var i = 0; i < count; i++)
        {
            Fail(factory());
        }

        return this;
    }

    /// <summary>Runs an arbitrary step (e.g. cancel the caller's token, then throw).</summary>
    public ScriptedAttempt Then(Func<CancellationToken, Task<string>> step) => Add(step);

    public ScriptedAttempt Succeed(string value = "ok") => Add(_ => Task.FromResult(value));

    /// <summary>Never completes on its own; ends only when the attempt token is cancelled (no timer created).</summary>
    public ScriptedAttempt Hang() => Add(async ct =>
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, ct);
        return "unreachable";
    });

    public Task<string> InvokeAsync(CancellationToken ct)
    {
        Func<CancellationToken, Task<string>> step;
        lock (_gate)
        {
            _dispatches.Add(_clock!.GetUtcNow());
            _tokens.Add(ct);
            step = _steps.Count > 0 ? _steps.Dequeue() : _ => throw new Xunit.Sdk.XunitException("Scripted attempt exhausted.");
        }

        return step(ct);
    }

    private ScriptedAttempt Add(Func<CancellationToken, Task<string>> step)
    {
        lock (_gate)
        {
            _steps.Enqueue(step);
        }

        return this;
    }
}
