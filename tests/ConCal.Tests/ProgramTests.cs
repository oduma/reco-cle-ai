using ConCal.Pipeline.Hosting;
using ConCal.Tests.Pipeline.Hosting;

namespace ConCal.Tests;

/// <summary>
/// Only the argument-rejection path is exercised through <see cref="Program.Main"/>: a zero-argument call would load
/// the real appsettings.json next to the test binaries. Every other path is covered through <see cref="ConCalApplication"/>.
/// </summary>
[Collection(ConsoleStateTestCollection.Name)]
public class ProgramTests
{
    [Fact]
    public async Task Main_WithAnyArgument_Returns2_WritesUsageToRealStderr_AndNothingToStdout()
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        int exitCode;
        try
        {
            Console.SetOut(stdout);
            Console.SetError(stderr);

            exitCode = await Program.Main(["--anything"]);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }

        exitCode.Should().Be(2);
        stdout.ToString().Should().BeEmpty();
        stderr.ToString().Should().Be(ConCalApplication.UsageMessage + Environment.NewLine);
    }
}
