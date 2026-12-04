using System.Reflection;
using System.Runtime.InteropServices;
using ConCal.Pipeline.Hosting;

namespace ConCal.Tests.Pipeline.Hosting;

[Collection(ConsoleStateTestCollection.Name)]
public class ConsoleShutdownSignalSourceTests
{
    [Fact]
    public void Register_RequestsSigtermFromTheFactory_AndDisposeReleasesIt()
    {
        var posix = Substitute.For<IDisposable>();
        PosixSignal? requested = null;
        Action<PosixSignalContext>? handler = null;
        var source = new ConsoleShutdownSignalSource((signal, h) =>
        {
            requested = signal;
            handler = h;
            return posix;
        });

        var registration = source.Register(() => true);

        requested.Should().Be(PosixSignal.SIGTERM);
        handler.Should().NotBeNull();
        var subscription = registration.Should().BeOfType<ConsoleShutdownSignalSource.Subscription>().Subject;
        subscription.PosixRegistration.Should().BeSameAs(posix);
        posix.DidNotReceive().Dispose();

        registration.Dispose();

        posix.Received(1).Dispose();
    }

    [Fact]
    public void Register_WhenSigtermIsUnsupported_StillSubscribesConsole_AndDisposesCleanly()
    {
        var source = new ConsoleShutdownSignalSource((_, _) => throw new PlatformNotSupportedException());

        var registration = source.Register(() => true);

        var subscription = registration.Should().BeOfType<ConsoleShutdownSignalSource.Subscription>().Subject;
        subscription.PosixRegistration.Should().BeNull();
        var act = registration.Dispose;
        act.Should().NotThrow();
    }

    [Fact]
    public void DefaultFactory_RegistersRealPosixSignal_AndDisposes()
    {
        var source = new ConsoleShutdownSignalSource();

        var registration = source.Register(() => false);

        var subscription = registration.Should().BeOfType<ConsoleShutdownSignalSource.Subscription>().Subject;
        subscription.PosixRegistration.Should().Match(r => r == null || r is PosixSignalRegistration);
        var act = registration.Dispose;
        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HandleCancelKeyPress_SetsCancelFromTheCallback(bool callbackResult)
    {
        var calls = 0;
        var source = new ConsoleShutdownSignalSource((_, _) => Substitute.For<IDisposable>());
        using var registration = source.Register(() =>
        {
            calls++;
            return callbackResult;
        });
        var subscription = (ConsoleShutdownSignalSource.Subscription)registration;
        var args = CreateCancelEventArgs();
        args.Cancel = !callbackResult;

        subscription.HandleCancelKeyPress(null, args);

        args.Cancel.Should().Be(callbackResult);
        calls.Should().Be(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HandlePosixSignal_SetsCancelFromTheCallback(bool callbackResult)
    {
        Action<PosixSignalContext>? handler = null;
        var source = new ConsoleShutdownSignalSource((_, h) =>
        {
            handler = h;
            return Substitute.For<IDisposable>();
        });
        using var registration = source.Register(() => callbackResult);
        var context = new PosixSignalContext(PosixSignal.SIGTERM) { Cancel = !callbackResult };

        handler!(context);

        context.Cancel.Should().Be(callbackResult);
    }

    [Fact]
    public void Register_RejectsNullCallback()
    {
        var source = new ConsoleShutdownSignalSource((_, _) => Substitute.For<IDisposable>());

        var act = () => source.Register(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("onSignal");
    }

    [Fact]
    public void Constructor_RejectsNullFactory()
    {
        var act = () => new ConsoleShutdownSignalSource(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("posixRegistrationFactory");
    }

    private static ConsoleCancelEventArgs CreateCancelEventArgs()
    {
        var ctor = typeof(ConsoleCancelEventArgs).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, [typeof(ConsoleSpecialKey)])!;
        return (ConsoleCancelEventArgs)ctor.Invoke([ConsoleSpecialKey.ControlC]);
    }
}
