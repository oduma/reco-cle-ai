using ConCal.Pipeline;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;
using static ConCal.Tests.Integration.TestSupport.ReportText;

namespace ConCal.Tests.Integration;

/// <summary>Scenario 5 (AC-7): isolated batch failures and the cross-stage consecutive-failure circuit breaker.</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class FailureIsolationIntegrationTests : IDisposable
{
    private readonly ConCalRunHarness _harness = new();

    public FailureIsolationIntegrationTests() =>
        _harness.WriteLlmSettings(
            ("CreditBatchSize", 1), ("AlbumBatchSize", 1), ("TrackBatchSize", 1),
            ("MaxConcurrency", 1), ("MaxConsecutiveBatchFailures", 2));

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task OneIsolatedFailurePerStage_WithSuccessesBetween_ContinuesWithoutTripping_AndExits1()
    {
        // Credit batches A1, A2, A3; album batches B1, B2, B3; track batches t1, t4, t5 (t2 and t3 are guarded).
        _harness.AddSong(Track(1), "T1", "A1", "", "B1", "");
        _harness.AddSong(Track(2), "T2", "A2", "", "B1", "");
        _harness.AddSong(Track(3), "T3", "A3", "", "B2", "");
        _harness.AddSong(Track(4), "T4", "A1", "", "B3", "");
        _harness.AddSong(Track(5), "T5", "A3", "", "B3", "");
        _harness.Gateway.FailWhen = call => call.Inputs.Contains("A2") || call.Inputs.Contains("B2") || call.Inputs.Contains("T4");

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.RuntimeFailure);
        _harness.Gateway.InputsFor(GatewayOperation.Credits).Should().Equal("A1", "A2", "A3");
        _harness.Gateway.InputsFor(GatewayOperation.Albums).Should().Equal("B1", "B2", "B3");
        _harness.Gateway.InputsFor(GatewayOperation.Titles).Should().Equal("T1", "T4", "T5");
        run.StderrLines.Should().HaveCount(3).And.OnlyContain(line => line.StartsWith("[ERR] Stage 1", StringComparison.Ordinal));
        run.StderrLines.Select(line => line[..24]).Should().Equal(
            "[ERR] Stage 1A (credits)", "[ERR] Stage 1B (albums) ", "[ERR] Stage 1C (tracks) ");
        run.Stderr.Should().NotContain("Circuit breaker");

        _harness.Output.ProcessingStatus().Should().BeEquivalentTo(new Dictionary<string, long>
        {
            [Track(1)] = 1, [Track(2)] = 0, [Track(3)] = 0, [Track(4)] = 0, [Track(5)] = 1,
        });
        _harness.Output.AssertNoRowsForPendingSongs();
        run.StdoutLines.Should().Contain(
        [
            Info("Pass 2 skipped: Pass 1 incomplete, pending tracks remain"),
            Info("  Outcome                 : Completed with errors"),
            Info("  Stage 1A |        3 |       2 |              1"),
            Info("  Stage 1B |        3 |       2 |              1"),
            Info("  Stage 1C |        3 |       2 |              1"),
        ]);
        _harness.AssertNoSentinels();
    }

    [Fact]
    public async Task FailureAtTheEndOf1A_ThenAtTheStartOf1B_TripsTheBreakerAcrossStages_AndHaltsTheRun()
    {
        _harness.AddSong(Track(1), "T1", "X1", "", "Y1", "");
        _harness.AddSong(Track(2), "T2", "X2", "", "Y2", "");
        _harness.Gateway.FailWhen = call => call.Inputs.Contains("X2") || call.Inputs.Contains("Y1");

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.RuntimeFailure);
        _harness.Gateway.InputsFor(GatewayOperation.Credits).Should().Equal("X1", "X2");
        _harness.Gateway.InputsFor(GatewayOperation.Albums).Should().Equal("Y1");
        _harness.Gateway.CallsFor(GatewayOperation.Titles).Should().BeEmpty();
        run.StderrLines.Should().Equal(
            Error("Stage 1A (credits) batch 2/2 failed (HTTP 503, transient=true, retries=2): Gemini returned HTTP 503 for this batch. Affected credits: x2"),
            Error("Stage 1B (albums) batch 1/2 failed (HTTP 503, transient=true, retries=2): Gemini returned HTTP 503 for this batch. Affected albums: y1"),
            Critical("Circuit breaker tripped after 2 consecutive failed batches (threshold 2); no further batches will be started."),
            Error("Run halted by circuit breaker: too many consecutive LLM batch failures. See the Final Run Report below."));
        run.StdoutLines.Should().Contain(
        [
            Info("Stage 1C (tracks) skipped: halted by circuit breaker"),
            Info("Pass 2 skipped: run halted by circuit breaker"),
            Info("  Outcome                 : Halted by circuit breaker"),
            Info("  Pass 2                  : skipped (run halted by circuit breaker)"),
        ]);
        _harness.Output.ProcessingStatus().Values.Should().OnlyContain(processed => processed == 0);
        _harness.Output.Count("song_artist_connections").Should().Be(0);
        _harness.Output.CachedCreditKeys().Should().Equal("x1");
        _harness.Output.CachedAlbumKeys().Should().BeEmpty();
        _harness.AssertNoSentinels();
    }

    private static string Track(int number) => $"file:///Music/Isolation/0{number}.mp3";
}
