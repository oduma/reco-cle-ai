using ConCal.Pipeline;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;
using static ConCal.Tests.Integration.TestSupport.ReportText;

namespace ConCal.Tests.Integration;

/// <summary>
/// Scenario 9 (AC-11): hostile terminal text from the library and the LLM reaches warning and error lines only in
/// sanitized form, and no secret or inner LLM detail is ever printed. (The sentinel check also runs at the end of the
/// scenario 1, 4, 5 and 6 tests and on the startup failure paths.)
/// </summary>
[Collection(SqliteTestCollection.Name)]
public sealed class SentinelIntegrationTests : IDisposable
{
    private const string EvilCredit = "Evil\u001b[31m‮Artist";
    private const string EvilAlbum = "Bad\u001b]0;pwned\u0007‭Album";
    private const string EvilFilename = "file:///Music/Evil/\u001b[2J⁦x.mp3";
    private const string PlainFilename = "file:///Music/Plain/02.mp3";

    private readonly ConCalRunHarness _harness = new();

    public SentinelIntegrationTests()
    {
        _harness.WriteLlmSettings(("CreditBatchSize", 1));
        _harness.AddSong(EvilFilename, "Evil Title", EvilCredit, "", "Fine Album", "");
        _harness.AddSong(PlainFilename, "Plain Title", "Plain", "", EvilAlbum, "");
        _harness.Gateway.FailWhen = call => call.Operation == GatewayOperation.Credits && call.Inputs.Contains(EvilCredit);
        _harness.Gateway.OmitWhen = (operation, input) => operation == GatewayOperation.Albums && input == EvilAlbum;
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task AnsiAndBidiInCreditsAlbumsAndFilenames_AreStrippedFromEveryErrorAndWarningLine()
    {
        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.RuntimeFailure);
        run.StderrLines.Should().Equal(Error(
            "Stage 1A (credits) batch 1/2 failed (HTTP 503, transient=true, retries=2): "
            + "Gemini returned HTTP 503 for this batch. Affected credits: evilartist"));
        run.StdoutLines.Should().Contain(
        [
            Warn("Stage 1B (albums) batch 1/1: no LLM result for 1 of 2 albums; left unresolved: badalbum"),
            Warn("Stage 1C: skipping track file:///Music/Evil/x.mp3 (an upstream credit or album is unresolved)"),
            Warn($"Stage 1C: skipping track {PlainFilename} (an upstream credit or album is unresolved)"),
        ]);
        IsTerminalSafe(run.Stdout).Should().BeTrue();
        IsTerminalSafe(run.Stderr).Should().BeTrue();
        _harness.AssertNoSentinels();
    }
}
