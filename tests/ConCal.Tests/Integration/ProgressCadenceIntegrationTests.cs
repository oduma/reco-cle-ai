using ConCal.Pipeline;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;
using static ConCal.Tests.Integration.TestSupport.ReportText;

namespace ConCal.Tests.Integration;

/// <summary>Scenario 10 (AC-10, integration smoke): progress is reported every N batches and on the last batch.</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class ProgressCadenceIntegrationTests : IDisposable
{
    private const string Stage1CProgress = "[INF] Stage 1C (tracks) batch ";

    private readonly ConCalRunHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task EveryTwoBatches_WithFive1CBatches_PrintsBatches2And4AndTheFinal5Only()
    {
        _harness.WriteSettings(settings =>
        {
            settings["Llm"]!["TrackBatchSize"] = 1;
            settings["Logging"]!["ProgressReportEveryNBatches"] = 2;
        });
        for (var i = 1; i <= 5; i++)
        {
            _harness.AddSong($"file:///Music/Cadence/0{i}.mp3", $"Title {i}", "Cadence Artist", "", "Cadence Album", "");
        }

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        run.StdoutLines.Where(line => line.StartsWith(Stage1CProgress, StringComparison.Ordinal)).Should().Equal(
            Info("Stage 1C (tracks) batch 2/5 | tracks 2/5 (40.0%) | n/a tracks/min | retries 0 | failed 0 | elapsed 00:00:00 | ETA 00:00:00"),
            Info("Stage 1C (tracks) batch 4/5 | tracks 4/5 (80.0%) | n/a tracks/min | retries 0 | failed 0 | elapsed 00:00:00 | ETA 00:00:00"),
            Info("Stage 1C (tracks) batch 5/5 | tracks 5/5 (100.0%) | n/a tracks/min | retries 0 | failed 0 | elapsed 00:00:00 | ETA 00:00:00"));
        _harness.Gateway.CallsFor(GatewayOperation.Titles).Should().HaveCount(5);
    }
}
