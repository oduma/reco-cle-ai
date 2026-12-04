using ConCal.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ConCal.Pipeline.Hosting;

/// <summary>
/// Everything the composition root takes from the process. <see cref="ConfigureServices"/> is a test-only override
/// hook applied after every production registration.
/// </summary>
internal sealed record ConCalRunEnvironment(
    string BaseDirectory,
    TextWriter Stdout,
    TextWriter Stderr,
    IEnvironmentVariableProvider Environment,
    TimeProvider TimeProvider,
    IShutdownSignalSource ShutdownSignals,
    Action<IServiceCollection>? ConfigureServices = null)
{
    /// <summary>The real process: executable directory, console streams, environment, clock and signals.</summary>
    public static ConCalRunEnvironment CreateDefault() => new(
        AppContext.BaseDirectory,
        Console.Out,
        Console.Error,
        new SystemEnvironmentVariableProvider(),
        TimeProvider.System,
        new ConsoleShutdownSignalSource());
}
