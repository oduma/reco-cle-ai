using ConCal.Pipeline;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;
using static ConCal.Tests.Integration.TestSupport.ReportText;

namespace ConCal.Tests.Integration;

/// <summary>Scenario 7 (AC-9): Pass 2 is idempotent over a normalized database and can be switched off.</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class Pass2IntegrationTests : IDisposable
{
    private readonly ConCalRunHarness _harness = new();

    public Pass2IntegrationTests()
    {
        HappyPathLibrary.Seed(_harness);
        _harness.Gateway = HappyPathLibrary.CreateGateway();
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task SecondRun_OverTheNormalizedDb_RenamesNothing_MakesNoGatewayCall_AndExits0()
    {
        (await _harness.RunAsync()).ExitCode.Should().Be(ExitCodes.Success);
        var normalized = _harness.Output.Connections();
        _harness.Gateway = new ScriptedLlmGateway();

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        _harness.Gateway.Calls.Should().BeEmpty();
        run.StdoutLines.Should().ContainInConsecutiveOrder(
            Info("Pass 2 Summary"),
            Info("  Distinct artists before : 9"),
            Info("  Merged variants         : 0"),
            Info("  Renamed variants        : 0"),
            Info("  Distinct artists after  : 9"),
            Info("  Updated rows            : 0"));
        run.StdoutLines.Should().Contain(
        [
            Info("Stage 1A: nothing to resolve (all 0 credits cached)"),
            Info("Stage 1B: nothing to resolve (all 0 albums cached)"),
            Info("Stage 1C: nothing to commit (no eligible tracks)"),
            Info("  Tracks processed (run)  : 0"),
            Info("  Stage 1A |        0 |       0 |              0"),
        ]);
        _harness.Output.Connections().Should().Equal(normalized);
    }

    [Fact]
    public async Task Pass2Disabled_PrintsTheSkipLine_AndLeavesTheUnmergedVariantsInPlace()
    {
        _harness.WriteLocalSettings("""{ "Normalization": { "RunPass2OnCompletion": false } }""");

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        run.StdoutLines.Should().Contain(
        [
            Info("Pass 2 skipped: disabled by configuration"),
            Info("  Pass 2                  : skipped (disabled by configuration)"),
            Info("  Outcome                 : Completed"),
        ]);
        run.Stdout.Should().NotContain("Pass 2 Summary");
        _harness.Output.Connections().Select(row => row.ArtistName).Should()
            .Contain(["Björk", "Bjork", "R.E.M.", "REM", "Jay-Z", "Jay Z"]);
    }
}
