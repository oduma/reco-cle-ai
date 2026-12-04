using ConCal.Domain;
using ConCal.Pipeline;
using ConCal.Pipeline.Hosting;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;
using static ConCal.Tests.Integration.TestSupport.ReportText;

namespace ConCal.Tests.Integration;

/// <summary>
/// Scenario 6 (AC-8): Ctrl+C while batch 2 of a stage is in flight (batch 1 has already returned and been persisted)
/// cancels that call, keeps batch 1's results, skips Pass 2 and exits 130; a re-run resumes without repeating work.
/// Sequential batches (MaxConcurrency = 1) and a TCS-gated gateway make the interleaving deterministic.
/// </summary>
[Collection(SqliteTestCollection.Name)]
public sealed class GracefulShutdownIntegrationTests : IDisposable
{
    private static readonly TimeSpan SafetyCap = TimeSpan.FromSeconds(30);

    private readonly ConCalRunHarness _harness = new();

    public GracefulShutdownIntegrationTests()
    {
        _harness.WriteLlmSettings(("CreditBatchSize", 1), ("AlbumBatchSize", 1), ("TrackBatchSize", 1), ("MaxConcurrency", 1));
        for (var i = 1; i <= 3; i++)
        {
            _harness.AddSong(Track(i), $"Cancel Title {i}", $"Cancel Artist {i}", "", $"Cancel Album {i}", "");
        }
    }

    public static TheoryData<GatewayOperation> Stages => new()
    {
        GatewayOperation.Credits,
        GatewayOperation.Albums,
        GatewayOperation.Titles,
    };

    public void Dispose() => _harness.Dispose();

    [Theory]
    [MemberData(nameof(Stages))]
    public async Task CtrlCDuringBatch2_CancelsIt_PersistsBatch1_SkipsPass2_AndExits130(GatewayOperation stage)
    {
        var run = await RunAndInterruptAsync(stage);

        run.ExitCode.Should().Be(ExitCodes.Cancelled);
        var calls = _harness.Gateway.CallsFor(stage);
        calls.Select(call => call.Ordinal).Should().Equal(1, 2);
        var output = _harness.Output;
        switch (stage)
        {
            case GatewayOperation.Credits:
                output.CachedCreditKeys().Should().Equal("cancel artist 1");
                output.CachedAlbumKeys().Should().BeEmpty();
                break;
            case GatewayOperation.Albums:
                output.CachedCreditKeys().Should().HaveCount(3);
                output.CachedAlbumKeys().Should().Equal("cancel album 1");
                break;
            default:
                output.CachedAlbumKeys().Should().HaveCount(3);
                output.ConnectionsFor(Track(1)).Select(row => (row.ArtistName, row.ArtistRankOrder, row.ArtistType))
                    .Should().Equal(("Cancel Artist 1", 1L, "main artist"));
                break;
        }

        output.ProcessingStatus().Should().BeEquivalentTo(new Dictionary<string, long>
        {
            [Track(1)] = stage == GatewayOperation.Titles ? 1 : 0,
            [Track(2)] = 0,
            [Track(3)] = 0,
        });
        output.AssertNoRowsForPendingSongs();
        _harness.Gateway.Calls.Should().HaveCount(CallsBefore(stage) + 2, "nothing starts after the shutdown request");
        run.StdoutLines.Should().Contain(
        [
            Warn(ShutdownCoordinator.ShutdownNotice),
            Info("Pass 2 skipped: run cancelled by user"),
            Info("  Outcome                 : Cancelled by user"),
        ]);
        run.Stderr.Should().BeEmpty("a cancelled in-flight batch is not a failure");
        _harness.AssertNoSentinels();
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public async Task Rerun_AfterCtrlC_RepeatsNoCachedKeyOrProcessedSong_CompletesPass2_AndExits0(GatewayOperation stage)
    {
        await RunAndInterruptAsync(stage);
        var cachedCredits = _harness.Output.CachedCreditKeys();
        var cachedAlbums = _harness.Output.CachedAlbumKeys();
        var processedTitles = _harness.Output.ProcessingStatus().Where(s => s.Value == 1)
            .Select(s => $"Cancel Title {s.Key[^5]}").ToList();
        _harness.Gateway = new ScriptedLlmGateway();

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        var credits = _harness.Gateway.InputsFor(GatewayOperation.Credits);
        credits.Select(CacheKeyNormalizer.Normalize).Should().NotIntersectWith(cachedCredits);
        credits.Should().HaveCount(3 - cachedCredits.Count);
        var albums = _harness.Gateway.InputsFor(GatewayOperation.Albums);
        albums.Select(CacheKeyNormalizer.Normalize).Should().NotIntersectWith(cachedAlbums);
        albums.Should().HaveCount(3 - cachedAlbums.Count);
        var titles = _harness.Gateway.InputsFor(GatewayOperation.Titles);
        titles.Should().NotIntersectWith(processedTitles);
        titles.Should().HaveCount(3 - processedTitles.Count);

        _harness.Output.ProcessingStatus().Values.Should().HaveCount(3).And.OnlyContain(processed => processed == 1);
        run.StdoutLines.Should().Contain([Info("Pass 2 Summary"), Info("  Outcome                 : Completed")]);
        _harness.AssertNoSentinels();
    }

    /// <summary>Blocks <paramref name="stage"/>'s second call, triggers Ctrl+C twice and awaits the run.</summary>
    private async Task<RunOutput> RunAndInterruptAsync(GatewayOperation stage)
    {
        _harness.Gateway.BlockWhen = call => call.Operation == stage && call.Ordinal == 2;
        var running = _harness.StartRun();

        var blocked = await _harness.Gateway.Blocked.WaitAsync(SafetyCap);
        blocked.Operation.Should().Be(stage);

        _harness.Signals.Trigger().Should().BeTrue("the first signal requests a graceful shutdown");
        _harness.Signals.Trigger().Should().BeFalse("a second signal lets the OS terminate the process");
        return await running.WaitAsync(SafetyCap);
    }

    /// <summary>Calls made by the stages before <paramref name="stage"/> (three items each, batch size 1).</summary>
    private static int CallsBefore(GatewayOperation stage) => 3 * (int)stage;

    private static string Track(int number) => $"file:///Music/Cancel/0{number}.mp3";
}
