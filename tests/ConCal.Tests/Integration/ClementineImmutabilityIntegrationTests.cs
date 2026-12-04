using ConCal.Pipeline;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;

namespace ConCal.Tests.Integration;

/// <summary>Scenario 2 (AC-3) plus the startup failure paths of scenario 9 (AC-11).</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class ClementineImmutabilityIntegrationTests : IDisposable
{
    private readonly ConCalRunHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task FullRun_LeavesClementineDbByteIdentical_WithTheSameWriteTime_AndNoSidecars()
    {
        HappyPathLibrary.Seed(_harness);
        _harness.Gateway = HappyPathLibrary.CreateGateway();
        var before = _harness.ClementineFingerprint();

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        _harness.ClementineFingerprint().Should().Be(before);
        _harness.ClementineSidecars().Should().BeEmpty();
        Directory.EnumerateFiles(_harness.Clementine.DirectoryPath).Select(Path.GetFileName)
            .Should().Equal("clementine.db");
    }

    [Fact]
    public async Task MissingClementineDb_Exits1_WithASanitizedError_AndCreatesNoFileAtAll()
    {
        var missing = Path.Combine(_harness.BaseDirectory, "clementine.db");
        _harness.WriteSettings(settings => settings["Database"]!["ClementineDbPath"] = "./clementine.db");

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.RuntimeFailure);
        run.StderrLines.Should().ContainSingle().Which.Should().Be(
            ReportText.Error($"Could not open the Clementine library at {missing}: The Clementine database file does not exist."));
        ReportText.IsTerminalSafe(run.Stderr).Should().BeTrue();
        File.Exists(missing).Should().BeFalse();
        File.Exists(_harness.OutputDbPath).Should().BeFalse("D1: the library is read before the output store is touched");
        _harness.FilesInBaseDirectory.Should().Equal("appsettings.json");
        _harness.Gateway.Calls.Should().BeEmpty();
        _harness.AssertNoSentinels();
    }

    [Fact]
    public async Task InvalidConfiguration_Exits2_BeforeAnyIo_AndPrintsNoSecret()
    {
        _harness.WriteLlmSettings(("MaxConcurrency", 0));

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.StartupFailure);
        run.Stderr.Should().Contain("MaxConcurrency");
        run.Stdout.Should().BeEmpty();
        _harness.FilesInBaseDirectory.Should().Equal("appsettings.json");
        _harness.Gateway.Calls.Should().BeEmpty();
        _harness.AssertNoSentinels();
    }
}
