namespace ConCal.Tests;

public class ProgramTests
{
    [Fact]
    public void Main_ReturnsZero()
    {
        var exitCode = Program.Main();

        exitCode.Should().Be(0);
    }
}
