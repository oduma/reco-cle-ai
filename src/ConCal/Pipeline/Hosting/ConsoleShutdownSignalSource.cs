using System.Runtime.InteropServices;

namespace ConCal.Pipeline.Hosting;

/// <summary>
/// Delivers Ctrl+C (<see cref="Console.CancelKeyPress"/>) and, where the platform supports it, SIGTERM
/// (<see cref="PosixSignalRegistration"/>) to the registered callback.
/// </summary>
internal sealed class ConsoleShutdownSignalSource : IShutdownSignalSource
{
    private readonly Func<PosixSignal, Action<PosixSignalContext>, IDisposable> _posixRegistrationFactory;

    public ConsoleShutdownSignalSource()
        : this(PosixSignalRegistration.Create)
    {
    }

    /// <summary>Test seam: <paramref name="posixRegistrationFactory"/> replaces <see cref="PosixSignalRegistration.Create"/>.</summary>
    internal ConsoleShutdownSignalSource(Func<PosixSignal, Action<PosixSignalContext>, IDisposable> posixRegistrationFactory)
    {
        ArgumentNullException.ThrowIfNull(posixRegistrationFactory);
        _posixRegistrationFactory = posixRegistrationFactory;
    }

    public IDisposable Register(Func<bool> onSignal)
    {
        ArgumentNullException.ThrowIfNull(onSignal);
        return new Subscription(onSignal, _posixRegistrationFactory);
    }

    /// <summary>One live registration; disposing it unsubscribes Ctrl+C and releases the SIGTERM registration.</summary>
    internal sealed class Subscription : IDisposable
    {
        private readonly Func<bool> _onSignal;

        public Subscription(Func<bool> onSignal, Func<PosixSignal, Action<PosixSignalContext>, IDisposable> posixRegistrationFactory)
        {
            _onSignal = onSignal;
            Console.CancelKeyPress += HandleCancelKeyPress;
            try
            {
                PosixRegistration = posixRegistrationFactory(PosixSignal.SIGTERM, HandlePosixSignal);
            }
            catch (PlatformNotSupportedException)
            {
                PosixRegistration = null;
            }
        }

        /// <summary>The SIGTERM registration, or <see langword="null"/> when the platform does not support it.</summary>
        internal IDisposable? PosixRegistration { get; }

        internal void HandleCancelKeyPress(object? sender, ConsoleCancelEventArgs e) => e.Cancel = _onSignal();

        internal void HandlePosixSignal(PosixSignalContext ctx) => ctx.Cancel = _onSignal();

        public void Dispose()
        {
            Console.CancelKeyPress -= HandleCancelKeyPress;
            PosixRegistration?.Dispose();
        }
    }
}
