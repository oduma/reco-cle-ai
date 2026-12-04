using ConCal.Pipeline.Hosting;

namespace ConCal.Tests.Pipeline.Hosting;

public class ShutdownCoordinatorTests
{
    [Fact]
    public void Token_IsNotCancelled_BeforeAnySignal()
    {
        using var stdout = new StringWriter();
        using var coordinator = new ShutdownCoordinator(stdout);

        coordinator.Token.IsCancellationRequested.Should().BeFalse();
        stdout.ToString().Should().BeEmpty();
    }

    [Fact]
    public void FirstSignal_ReturnsTrue_CancelsToken_AndPrintsNoticeOnce()
    {
        using var stdout = new StringWriter();
        using var coordinator = new ShutdownCoordinator(stdout);

        var cancelTermination = coordinator.OnSignal();

        cancelTermination.Should().BeTrue();
        coordinator.Token.IsCancellationRequested.Should().BeTrue();
        stdout.ToString().Should().Be(
            "[WRN] " + ShutdownCoordinator.ShutdownNotice + Environment.NewLine);
        ShutdownCoordinator.ShutdownNotice.Should().Be(
            "Shutdown requested: finishing in-flight batches and saving progress... press Ctrl+C again to force quit.");
    }

    [Fact]
    public void SecondAndThirdSignals_ReturnFalse_AndPrintNothingMore()
    {
        using var stdout = new StringWriter();
        using var coordinator = new ShutdownCoordinator(stdout);
        coordinator.OnSignal();
        var afterFirst = stdout.ToString();

        coordinator.OnSignal().Should().BeFalse();
        coordinator.OnSignal().Should().BeFalse();

        stdout.ToString().Should().Be(afterFirst);
        coordinator.Token.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public async Task ParallelSignals_ExactlyOneReturnsTrue_AndNoticePrintedOnce()
    {
        using var stdout = new StringWriter();
        var synchronized = TextWriter.Synchronized(stdout);
        using var coordinator = new ShutdownCoordinator(synchronized);
        using var start = new ManualResetEventSlim();

        var tasks = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() =>
            {
                start.Wait();
                return coordinator.OnSignal();
            }))
            .ToArray();
        start.Set();
        var results = await Task.WhenAll(tasks);

        results.Count(r => r).Should().Be(1);
        results.Count(r => !r).Should().Be(31);
        stdout.ToString().Split(ShutdownCoordinator.ShutdownNotice).Length.Should().Be(2);
        coordinator.Token.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public void Constructor_RejectsNullWriter()
    {
        var act = () => new ShutdownCoordinator(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("stdout");
    }

    [Fact]
    public void Dispose_DisposesTheTokenSource()
    {
        using var stdout = new StringWriter();
        var coordinator = new ShutdownCoordinator(stdout);
        var token = coordinator.Token;

        coordinator.Dispose();

        var act = () => token.WaitHandle;
        act.Should().Throw<ObjectDisposedException>();
    }
}
