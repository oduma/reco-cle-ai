using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Llm;
using ConCal.Llm.Resilience;
using ConCal.Tests.Llm.TestSupport;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Wires a <see cref="ConCalLlmGateway"/> to a <see cref="FakeContentTransport"/>, the real
/// <see cref="LlmResilientExecutor"/> and <see cref="RequestThrottler"/>, a <see cref="ManualTimeProvider"/> and a
/// <see cref="FixedJitterSource"/>. Defaults: MaxRetries 2, Initial 1s, Max 60s, no jitter, no throttle, 5 s
/// per-attempt timeout.
/// </summary>
internal sealed class GatewayHarness
{
    public GatewayHarness(Action<LlmOptions>? configure = null)
    {
        Options = new ConCalOptions();
        Options.Llm.Retry.MaxRetries = 2;
        Options.Llm.Retry.InitialBackoffMs = 1000;
        Options.Llm.Retry.MaxBackoffMs = 60000;
        Options.Llm.Retry.UseJitter = false;
        Options.Llm.MinDelayBetweenRequestsMs = 0;
        Options.Llm.RequestTimeoutSeconds = 5;
        configure?.Invoke(Options.Llm);

        var wrapped = Microsoft.Extensions.Options.Options.Create(Options);
        Throttler = new RequestThrottler(wrapped, Clock);
        Executor = new LlmResilientExecutor(wrapped, Clock, new FixedJitterSource(0.5), Throttler);
        Gateway = new ConCalLlmGateway(wrapped, Transport, Executor);
    }

    public ManualTimeProvider Clock { get; } = new();

    public ConCalOptions Options { get; }

    public FakeContentTransport Transport { get; } = new();

    public RequestThrottler Throttler { get; }

    public LlmResilientExecutor Executor { get; }

    public IConCalLlmGateway Gateway { get; }

    public TimeSpan AttemptTimeout => TimeSpan.FromSeconds(Options.Llm.RequestTimeoutSeconds);

    /// <summary>The most recently started call.</summary>
    public Task? Current { get; private set; }

    /// <summary>Starts a call on the thread pool so the test thread stays free to drive the clock.</summary>
    public Task<GatewayOutcome> Start(GatewayCase @case, BatchKind kind = BatchKind.Valid, CancellationToken ct = default)
    {
        var run = Task.Run(() => @case.Invoke(Gateway, kind, ct));
        Current = run;
        return run;
    }

    /// <summary>Waits for the backoff timer of retry <paramref name="retry"/> (1-based) and advances through it.</summary>
    public Task AdvanceBackoffAsync(int retry) =>
        Clock.AdvanceWhenPendingAsync(
            BackoffCalculator.BaseDelay(retry, Options.Llm.Retry), Current);

    /// <summary>Advances through every backoff of a run that fails <paramref name="retries"/> + 1 times.</summary>
    public async Task AdvanceAllBackoffsAsync(int retries)
    {
        for (var retry = 1; retry <= retries; retry++)
        {
            await AdvanceBackoffAsync(retry);
        }
    }

    /// <summary>Awaits completion with the real-time safety cap, so a hung pipeline fails loudly.</summary>
    public Task<T> Finish<T>(Task<T> task) => task.WaitAsync(Clock.SafetyCap);
}
