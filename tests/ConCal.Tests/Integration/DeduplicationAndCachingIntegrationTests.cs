using ConCal.Domain;
using ConCal.Pipeline;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;

namespace ConCal.Tests.Integration;

/// <summary>Scenario 3 (AC-4): credit/album deduplication within a run and cache reuse across restarts.</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class DeduplicationAndCachingIntegrationTests : IDisposable
{
    private const string BeyonceNfc = "Beyoncé";
    private const string BeyonceNfd = "Beyoncé";

    private readonly ConCalRunHarness _harness = new();

    public DeduplicationAndCachingIntegrationTests()
    {
        // One credit in artist, album-artist and composer, in case, whitespace and NFC/NFD variants; two VA
        // album artists; one album in three spellings.
        _harness.AddSong("file:///Music/Dedupe/01.mp3", "Formation", BeyonceNfc, "  beyoncé  ", "Lemonade", "BEYONCÉ");
        _harness.AddSong("file:///Music/Dedupe/02.mp3", "Hold Up", BeyonceNfd, "VA", "LEMONADE ", "");
        _harness.AddSong("file:///Music/Dedupe/03.mp3", "Sorry", "Other Artist", "Various Artists", " Lemonade", "beyoncé");
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task FirstRun_SendsEachNormalizedCreditAndAlbumOnce_AndNeverAVariousArtistsPlaceholder()
    {
        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        var credits = _harness.Gateway.InputsFor(GatewayOperation.Credits);
        credits.Select(CacheKeyNormalizer.Normalize).Should().Equal("beyoncé", "other artist");
        credits.Should().NotContain(["VA", "Various Artists"]);
        _harness.Gateway.InputsFor(GatewayOperation.Albums).Should().Equal("Lemonade");
        _harness.Gateway.InputsFor(GatewayOperation.Titles).Should().BeEquivalentTo("Formation", "Hold Up", "Sorry");
        _harness.Output.CachedCreditKeys().Should().Equal("beyoncé", "other artist");
        _harness.Output.CachedAlbumKeys().Should().Equal("lemonade");
    }

    [Fact]
    public async Task SecondRun_SendsOnlyTheNewKeys_AndPrompt3OnlyForTheNewSongs()
    {
        (await _harness.RunAsync()).ExitCode.Should().Be(ExitCodes.Success);
        _harness.AddSong("file:///Music/Dedupe/04.mp3", "New One", BeyonceNfd, "", "lemonade", "");
        _harness.AddSong("file:///Music/Dedupe/05.mp3", "Fresh", "Fresh Artist", "VA", "Fresh Album", BeyonceNfc);
        _harness.Gateway = new ScriptedLlmGateway();

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        _harness.Gateway.InputsFor(GatewayOperation.Credits).Should().Equal("Fresh Artist");
        _harness.Gateway.InputsFor(GatewayOperation.Albums).Should().Equal("Fresh Album");
        _harness.Gateway.InputsFor(GatewayOperation.Titles).Should().Equal("New One", "Fresh");
        run.Stdout.Should().Contain("Library songs       : 5 total | 3 processed | 2 pending | 0 orphaned pending");
        run.Stdout.Should().Contain("Unique credits      : 1 cached | 1 uncached");
        run.Stdout.Should().Contain("Unique albums       : 1 cached | 1 uncached");
        _harness.Output.ProcessingStatus().Values.Should().HaveCount(5).And.OnlyContain(processed => processed == 1);
    }
}
