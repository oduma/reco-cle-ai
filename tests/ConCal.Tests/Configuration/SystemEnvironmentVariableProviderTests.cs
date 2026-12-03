using ConCal.Configuration;

namespace ConCal.Tests.Configuration;

/// <summary>Issue #101: the production provider delegates to the real process environment.</summary>
public class SystemEnvironmentVariableProviderTests
{
    private static string UniqueName() => "CONCAL_TEST_ENV_" + Guid.NewGuid().ToString("N");

    [Fact]
    public void Implements_IEnvironmentVariableProvider()
    {
        new SystemEnvironmentVariableProvider().Should().BeAssignableTo<IEnvironmentVariableProvider>();
    }

    [Fact]
    public void GetEnvironmentVariable_SetVariable_ReturnsItsValue()
    {
        var name = UniqueName();
        const string value = "  concal-value-42  ";
        try
        {
            Environment.SetEnvironmentVariable(name, value);

            new SystemEnvironmentVariableProvider().GetEnvironmentVariable(name).Should().Be(value);
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }

        Environment.GetEnvironmentVariable(name).Should().BeNull();
    }

    [Fact]
    public void GetEnvironmentVariable_UnsetVariable_ReturnsNull()
    {
        var name = UniqueName();

        new SystemEnvironmentVariableProvider().GetEnvironmentVariable(name).Should().BeNull();
    }
}
