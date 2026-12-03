using ConCal.Configuration;

namespace ConCal.Tests.Configuration;

/// <summary>Issue #100 D4: OS-dependent path comparison is selected by an explicit flag so both branches are testable.</summary>
public class PathComparisonTests
{
    [Fact]
    public void For_Windows_ReturnsOrdinalIgnoreCase()
    {
        PathComparison.For(isWindows: true).Should().Be(StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void For_NonWindows_ReturnsOrdinal()
    {
        PathComparison.For(isWindows: false).Should().Be(StringComparison.Ordinal);
    }
}
