using ConCal.Abstractions;
using ConCal.Configuration;
using ConCal.Llm.Transport;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;

namespace ConCal.Llm.Resilience;

/// <summary>
/// Polly-based retry + per-attempt timeout + throttling around one LLM attempt (Epic #96 FR-7, FR-6.5).
/// </summary>
/// <remarks>
/// Each attempt first waits for a throttle slot (outside the attempt budget), then runs under a per-attempt timeout on
/// the injected <see cref="TimeProvider"/>. Retry delays honour a parsed <c>Retry-After</c> for that retry only, and
/// otherwise use <see cref="BackoffCalculator"/>. An <see cref="OperationCanceledException"/> raised while the caller's
/// token is cancelled, <see cref="MissingGeminiApiKeyException"/> and <see cref="ArgumentException"/> propagate
/// unwrapped; every other failure (even one racing a caller cancellation) becomes a leak-free
/// <see cref="LlmBatchException"/>.
/// </remarks>
internal sealed class LlmResilientExecutor
{
    private readonly LlmOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly IJitterSource _jitter;
    private readonly RequestThrottler _throttler;
    private readonly TimeSpan _attemptTimeout;
    private readonly ResiliencePipeline _pipeline;

    /// <summary>Creates the executor.</summary>
    public LlmResilientExecutor(
        IOptions<ConCalOptions> options, TimeProvider timeProvider, IJitterSource jitter, RequestThrottler throttler)
    {
        _options = options.Value.Llm;
        _timeProvider = timeProvider;
        _jitter = jitter;
        _throttler = throttler;
        _attemptTimeout = TimeSpan.FromSeconds(_options.RequestTimeoutSeconds);
        _pipeline = BuildPipeline();
    }

    /// <summary>Runs <paramref name="attempt"/> with retries and returns its value plus the retries performed.</summary>
    /// <param name="operationName">A safe, human-readable operation label used in failure messages.</param>
    /// <param name="attempt">One attempt; receives a token cancelled on caller cancellation or per-attempt timeout.</param>
    /// <param name="callerToken">The caller's token; its cancellation propagates as <see cref="OperationCanceledException"/>.</param>
    /// <exception cref="LlmBatchException">The attempt failed non-retryably or exhausted its retries.</exception>
    public async Task<(T Value, int RetryCount)> ExecuteAsync<T>(
        string operationName, Func<CancellationToken, Task<T>> attempt, CancellationToken callerToken)
    {
        var attempts = 0;
        try
        {
            var value = await _pipeline.ExecuteAsync(
                async ct =>
                {
                    await _throttler.WaitAsync(ct).ConfigureAwait(false);
                    ct.ThrowIfCancellationRequested();
                    attempts++;
                    return await RunAttemptAsync(attempt, ct).ConfigureAwait(false);
                },
                callerToken).ConfigureAwait(false);
            return (value, attempts - 1);
        }
        catch (Exception ex) when (ex is not (MissingGeminiApiKeyException or ArgumentException)
            && !(ex is OperationCanceledException && callerToken.IsCancellationRequested))
        {
            var failure = LlmFailureClassifier.Classify(ex);
            var retries = attempts - 1;
            throw new LlmBatchException(
                $"{operationName} failed after {retries} retries: {failure.Describe()}",
                failure.IsRetryable,
                retries,
                failure.HttpStatusCode,
                ex,
                failure.ProviderStatus,
                failure.ProviderMessage);
        }
    }

    private async Task<T> RunAttemptAsync<T>(Func<CancellationToken, Task<T>> attempt, CancellationToken callerToken)
    {
        using var timeout = new CancellationTokenSource(_attemptTimeout, _timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(callerToken, timeout.Token);
        return await attempt(linked.Token).ConfigureAwait(false);
    }

    private ResiliencePipeline BuildPipeline()
    {
        var builder = new ResiliencePipelineBuilder { TimeProvider = _timeProvider };
        if (_options.Retry.MaxRetries > 0)
        {
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = _options.Retry.MaxRetries,
                ShouldHandle = args => ValueTask.FromResult(
                    args.Outcome.Exception is { } ex
                    && !args.Context.CancellationToken.IsCancellationRequested
                    && LlmFailureClassifier.Classify(ex).IsRetryable),
                DelayGenerator = args => ValueTask.FromResult<TimeSpan?>(
                    RetryDelay(args.AttemptNumber + 1, args.Outcome.Exception)),
            });
        }

        return builder.Build();
    }

    /// <summary>The parsed <c>Retry-After</c> of a transport failure when present, else the computed backoff.</summary>
    private TimeSpan RetryDelay(int retry, Exception? lastFailure) =>
        lastFailure is GeminiTransportException transport
        && RetryAfterParser.Parse(transport.RetryAfter, _timeProvider.GetUtcNow(), _options.Retry.MaxBackoffMs) is { } retryAfter
            ? retryAfter
            : BackoffCalculator.Delay(retry, _options.Retry, _jitter);
}
