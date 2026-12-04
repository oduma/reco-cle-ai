using ConCal.Pipeline.Startup;

namespace ConCal.Tests.Pipeline.Startup;

public sealed class ConfigurationLoadExceptionTests
{
    [Fact]
    public void CarriesMessage_AndMapsToExitCodeTwo()
    {
        var ex = new ConfigurationLoadException("appsettings.json could not be read.");

        ex.Message.Should().Be("appsettings.json could not be read.");
        ex.InnerException.Should().BeNull();
        ConfigurationLoadException.ExitCode.Should().Be(2);
    }
}
