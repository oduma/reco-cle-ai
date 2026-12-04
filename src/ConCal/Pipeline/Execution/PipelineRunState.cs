namespace ConCal.Pipeline.Execution;

/// <summary>
/// Shared state for one pipeline run. Holds the consecutive-batch-failure circuit breaker, whose counter is
/// shared across Stages 1A, 1B and 1C and never reset between stages, and a stage token that is cancelled
/// by either a shutdown request or a tripped breaker.
/// </summary>
internal sealed class PipelineRunState : IDisposable
{
    private readonly CancellationToken _shutdownToken;
    private readonly int _maxConsecutiveFailures;
    private readonly CancellationTokenSource _breaker = new();
    private readonly CancellationTokenSource _stage;
    private int _consecutiveFailures;
    private int _tripped;

    public PipelineRunState(CancellationToken shutdownToken, int maxConsecutiveFailures)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConsecutiveFailures, 1);

        _shutdownToken = shutdownToken;
        _maxConsecutiveFailures = maxConsecutiveFailures;
        _stage = CancellationTokenSource.CreateLinkedTokenSource(shutdownToken, _breaker.Token);
    }

    /// <summary>Cancelled when shutdown is requested or the circuit breaker trips.</summary>
    public CancellationToken StageToken => _stage.Token;

    public bool IsShutdownRequested => _shutdownToken.IsCancellationRequested;

    public bool IsCircuitBreakerTripped => Volatile.Read(ref _tripped) == 1;

    public bool IsHalted => IsShutdownRequested || IsCircuitBreakerTripped;

    public int ConsecutiveFailures => Volatile.Read(ref _consecutiveFailures);

    public void RecordBatchSuccess() => Interlocked.Exchange(ref _consecutiveFailures, 0);

    /// <summary>
    /// Records a failed batch. Returns <see langword="true"/> only to the single caller that trips the breaker,
    /// so the halt message is logged exactly once.
    /// </summary>
    public bool RecordBatchFailure()
    {
        if (Interlocked.Increment(ref _consecutiveFailures) < _maxConsecutiveFailures
            || Interlocked.CompareExchange(ref _tripped, 1, 0) != 0)
        {
            return false;
        }

        _breaker.Cancel();
        return true;
    }

    public void Dispose()
    {
        _stage.Dispose();
        _breaker.Dispose();
    }
}
