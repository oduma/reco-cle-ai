namespace ConCal.Pipeline.Hosting;

/// <summary>A source of OS shutdown requests (Ctrl+C, SIGTERM), abstracted so the composition root is testable.</summary>
internal interface IShutdownSignalSource
{
    /// <summary>
    /// Subscribes <paramref name="onSignal"/> until the returned registration is disposed. The callback returns
    /// <see langword="true"/> when the OS termination should be cancelled (first signal: graceful shutdown) and
    /// <see langword="false"/> when the process should be allowed to terminate (second signal: force quit).
    /// </summary>
    IDisposable Register(Func<bool> onSignal);
}
