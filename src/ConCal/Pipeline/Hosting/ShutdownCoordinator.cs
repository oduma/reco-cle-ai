namespace ConCal.Pipeline.Hosting;

/// <summary>
/// Turns the first shutdown signal into a cancelled <see cref="Token"/> (graceful: in-flight batches finish and
/// progress is saved) and lets every later signal through so a second Ctrl+C force-quits. Thread-safe.
/// </summary>
internal sealed class ShutdownCoordinator : IDisposable
{
    public const string ShutdownNotice =
        "Shutdown requested: finishing in-flight batches and saving progress... press Ctrl+C again to force quit.";

    private readonly CancellationTokenSource _cts = new();
    private readonly TextWriter _stdout;
    private int _signalled;

    public ShutdownCoordinator(TextWriter stdout)
    {
        ArgumentNullException.ThrowIfNull(stdout);
        _stdout = stdout;
    }

    public CancellationToken Token => _cts.Token;

    /// <summary>Returns <see langword="true"/> (cancel the OS termination) only for the first signal.</summary>
    public bool OnSignal()
    {
        if (Interlocked.Exchange(ref _signalled, 1) != 0)
        {
            return false;
        }

        _stdout.WriteLine($"[WRN] {ShutdownNotice}");
        _stdout.Flush();
        _cts.Cancel();
        return true;
    }

    public void Dispose() => _cts.Dispose();
}
