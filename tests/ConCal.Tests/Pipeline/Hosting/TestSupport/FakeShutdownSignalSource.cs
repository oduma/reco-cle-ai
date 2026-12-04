using ConCal.Pipeline.Hosting;

namespace ConCal.Tests.Pipeline.Hosting.TestSupport;

/// <summary>Captures the registered callback so a test can raise "signals" deterministically.</summary>
internal sealed class FakeShutdownSignalSource : IShutdownSignalSource
{
    private Func<bool>? _onSignal;

    public int RegisterCount { get; private set; }

    public int DisposeCount { get; private set; }

    public IDisposable Register(Func<bool> onSignal)
    {
        RegisterCount++;
        _onSignal = onSignal;
        return new Registration(this);
    }

    /// <summary>Raises a signal as the OS would; returns whether termination was cancelled.</summary>
    public bool Raise() =>
        (_onSignal ?? throw new InvalidOperationException("No callback registered.")).Invoke();

    private sealed class Registration(FakeShutdownSignalSource owner) : IDisposable
    {
        public void Dispose() => owner.DisposeCount++;
    }
}
