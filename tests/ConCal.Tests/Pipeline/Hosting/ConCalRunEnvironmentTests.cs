using ConCal.Configuration;
using ConCal.Pipeline.Hosting;

namespace ConCal.Tests.Pipeline.Hosting;

[Collection(ConsoleStateTestCollection.Name)]
public class ConCalRunEnvironmentTests
{
    [Fact]
    public void CreateDefault_UsesTheExecutableDirectory_TheRealConsole_AndSystemImplementations()
    {
        var env = ConCalRunEnvironment.CreateDefault();

        env.BaseDirectory.Should().Be(AppContext.BaseDirectory);
        env.Stdout.Should().BeSameAs(Console.Out);
        env.Stderr.Should().BeSameAs(Console.Error);
        env.Environment.Should().BeOfType<SystemEnvironmentVariableProvider>();
        env.TimeProvider.Should().BeSameAs(TimeProvider.System);
        env.ShutdownSignals.Should().BeOfType<ConsoleShutdownSignalSource>();
        env.ConfigureServices.Should().BeNull();
    }
}
