namespace ConCal.Pipeline.Execution;

/// <summary>
/// Shared state for one pipeline run. Holds the consecutive-batch-failure circuit breaker, whose counter is
/// shared across Stages 1A, 1B and 1C and never reset between stages, the fatal-error halt (HTTP 401/403/404), and a
/// stage token that is cancelled by a shutdown request or by either halt. The halt reason is a single atomic field, so
/// the circuit-breaker and fatal-error halts are mutually exclusive and exactly one caller ever wins the halt.
/// </summary>
internal sealed class PipelineRunState : IDisposable
{
    private const int None = 0;
    private const int CircuitBreaker = 1;
    private const int FatalError = 2;

    private readonly CancellationToken _shutdownToken;
    private readonly int _maxConsecutiveFailures;
    private readonly CancellationTokenSource _breaker = new();
    private readonly CancellationTokenSource _stage;
    private int _consecutiveFailures;
    private int _haltReason;

    public PipelineRunState(CancellationToken shutdownToken, int maxConsecutiveFailures)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConsecutiveFailures, 1);

        _shutdownToken = shutdownToken;
        _maxConsecutiveFailures = maxConsecutiveFailures;
        _stage = CancellationTokenSource.CreateLinkedTokenSource(shutdownToken, _breaker.Token);
    }

    /// <summary>Cancelled when shutdown is requested, the circuit breaker trips, or a fatal error halts the run.</summary>
    public CancellationToken StageToken => _stage.Token;

    public bool IsShutdownRequested => _shutdownToken.IsCancellationRequested;

    public bool IsCircuitBreakerTripped => Volatile.Read(ref _haltReason) == CircuitBreaker;

    public bool IsFatalErrorHalted => Volatile.Read(ref _haltReason) == FatalError;

    public bool IsHalted => IsShutdownRequested || Volatile.Read(ref _haltReason) != None;

    public int ConsecutiveFailures => Volatile.Read(ref _consecutiveFailures);

    public void RecordBatchSuccess() => Interlocked.Exchange(ref _consecutiveFailures, 0);

    /// <summary>
    /// Records a failed batch. Returns <see langword="true"/> only to the single caller that trips the breaker,
    /// so the halt message is logged exactly once; once the run has halted for any reason it returns <see langword="false"/>.
    /// </summary>
    public bool RecordBatchFailure() =>
        Interlocked.Increment(ref _consecutiveFailures) >= _maxConsecutiveFailures && TryHalt(CircuitBreaker);

    /// <summary>
    /// Records a run-fatal batch failure (HTTP 401/403/404) and halts immediately regardless of the threshold.
    /// Returns <see langword="true"/> only to the single caller that halts the run.
    /// </summary>
    public bool RecordFatalBatchFailure()
    {
        Interlocked.Increment(ref _consecutiveFailures);
        return TryHalt(FatalError);
    }

    public void Dispose()
    {
        _stage.Dispose();
        _breaker.Dispose();
    }

    private bool TryHalt(int reason)
    {
        if (Interlocked.CompareExchange(ref _haltReason, reason, None) != None)
        {
            return false;
        }

        _breaker.Cancel();
        return true;
    }
}
