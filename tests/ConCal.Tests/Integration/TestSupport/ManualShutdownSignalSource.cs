using ConCal.Pipeline.Hosting;

namespace ConCal.Tests.Integration.TestSupport;

/// <summary>
/// Captures the composition root's shutdown callback so a test can raise Ctrl+C deterministically with
/// <see cref="Trigger"/>. The callback is kept after the registration is disposed, so a late second signal still
/// reaches the (already signalled) coordinator and reports <see langword="false"/> exactly as the OS would see it.
/// </summary>
internal sealed class ManualShutdownSignalSource : IShutdownSignalSource
{
    private Func<bool>? _onSignal;
    private int _registrations;

    public int Registrations => Volatile.Read(ref _registrations);

    public IDisposable Register(Func<bool> onSignal)
    {
        ArgumentNullException.ThrowIfNull(onSignal);
        Volatile.Write(ref _onSignal, onSignal);
        Interlocked.Increment(ref _registrations);
        return new Registration();
    }

    /// <summary>Raises a signal; returns whether the OS termination was cancelled (graceful shutdown).</summary>
    public bool Trigger() =>
        (Volatile.Read(ref _onSignal) ?? throw new InvalidOperationException("No shutdown callback registered yet."))();

    private sealed class Registration : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
