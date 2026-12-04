using ConCal.Pipeline;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;
using static ConCal.Tests.Integration.TestSupport.ReportText;

namespace ConCal.Tests.Integration;

/// <summary>Scenario 4 (AC-6): a failed Stage 1A batch keeps its dependent songs pending until a healthy re-run.</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class UpstreamGuardIntegrationTests : IDisposable
{
    private const string Healthy = "file:///Music/Guard/01.mp3";
    private const string NeedsKAsArtist = "file:///Music/Guard/02.mp3";
    private const string NeedsKAsComposer = "file:///Music/Guard/03.mp3";
    private const string BrokenCredit = "Broken Artist";

    private readonly ConCalRunHarness _harness = new();

    public UpstreamGuardIntegrationTests()
    {
        _harness.WriteLlmSettings(("CreditBatchSize", 1));
        _harness.AddSong(Healthy, "Fine", "Healthy Artist", "", "Guard Album", "");
        _harness.AddSong(NeedsKAsArtist, "Needs K", BrokenCredit, "", "Guard Album", "");
        _harness.AddSong(NeedsKAsComposer, "Composer Needs K", "Healthy Artist", "", "Guard Album", BrokenCredit);
        _harness.Gateway.FailWhen = call => call.Operation == GatewayOperation.Credits && call.Inputs.Contains(BrokenCredit);
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task FailedCreditBatch_LeavesDependentSongsPending_CommitsTheRest_SkipsPass2_AndExits1()
    {
        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.RuntimeFailure);
        _harness.Output.ProcessingStatus().Should().BeEquivalentTo(new Dictionary<string, long>
        {
            [Healthy] = 1,
            [NeedsKAsArtist] = 0,
            [NeedsKAsComposer] = 0,
        });
        _harness.Output.ConnectionsFor(Healthy).Should().ContainSingle().Which.ArtistName.Should().Be("Healthy Artist");
        _harness.Output.AssertNoRowsForPendingSongs();

        _harness.Gateway.InputsFor(GatewayOperation.Titles).Should().Equal("Fine");
        run.StderrLines.Should().ContainSingle().Which.Should().Be(Error(
            "Stage 1A (credits) batch 2/2 failed (HTTP 503, transient=true, retries=2): "
            + "Gemini returned HTTP 503 for this batch. Affected credits: broken artist"));
        run.StdoutLines.Should().Contain(
        [
            Warn($"Stage 1C: skipping track {NeedsKAsArtist} (an upstream credit or album is unresolved)"),
            Warn($"Stage 1C: skipping track {NeedsKAsComposer} (an upstream credit or album is unresolved)"),
            Info("Pass 2 skipped: Pass 1 incomplete, pending tracks remain"),
            Info("  Outcome                 : Completed with errors"),
            Info("  Remaining pending       : 2"),
        ]);
        run.Stdout.Should().NotContain("Pass 2 Summary");
        _harness.AssertNoSentinels();
    }

    [Fact]
    public async Task HealthyRerun_ResolvesOnlyTheFailedKey_CommitsTheSkippedSongs_RunsPass2_AndExits0()
    {
        (await _harness.RunAsync()).ExitCode.Should().Be(ExitCodes.RuntimeFailure);
        _harness.Gateway = new ScriptedLlmGateway();

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        _harness.Gateway.InputsFor(GatewayOperation.Credits).Should().Equal(BrokenCredit);
        _harness.Gateway.CallsFor(GatewayOperation.Albums).Should().BeEmpty();
        _harness.Gateway.InputsFor(GatewayOperation.Titles).Should().Equal("Needs K", "Composer Needs K");
        _harness.Output.ProcessingStatus().Values.Should().OnlyContain(processed => processed == 1);
        _harness.Output.ConnectionsFor(NeedsKAsComposer).Select(row => (row.ArtistName, row.ArtistType))
            .Should().Equal(("Healthy Artist", "main artist"), (BrokenCredit, "composer"));
        run.StdoutLines.Should().Contain(Info("Pass 2 Summary"));
        run.Stderr.Should().BeEmpty();
        _harness.AssertNoSentinels();
    }
}
