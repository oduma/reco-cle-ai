using ConCal.Pipeline;
using ConCal.Tests.Integration.TestSupport;
using ConCal.Tests.Persistence.TestSupport;
using static ConCal.Tests.Integration.TestSupport.ReportText;

namespace ConCal.Tests.Integration;

/// <summary>Scenario 8 (AC-2): appsettings.Local.json replaces arrays whole, end to end.</summary>
[Collection(SqliteTestCollection.Name)]
public sealed class ConfigLayeringIntegrationTests : IDisposable
{
    private const string PopCompilation = "file:///Music/Pop-Compilations/Album1/a.mp3";
    private const string CustomCompilation = "file:///Music/Custom/Mix/b.mp3";

    private readonly ConCalRunHarness _harness = new();

    public ConfigLayeringIntegrationTests()
    {
        _harness.AddSong(PopCompilation, "A", "Artist A", "", "Album1", "");
        _harness.AddSong(CustomCompilation, "B", "Artist B", "", "Mix", "");
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task BaseSettingsOnly_UseTheCommittedTokens()
    {
        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        IsCollection(PopCompilation).Should().Be(1);
        IsCollection(CustomCompilation).Should().Be(0);
    }

    [Fact]
    public async Task LocalPathMatchTokens_ReplaceTheBaseArray_SoOnlyCustomPathsAreCollections()
    {
        _harness.WriteLocalSettings("""{ "Collections": { "PathMatchTokens": ["Custom"] } }""");

        var run = await _harness.RunAsync();

        run.ExitCode.Should().Be(ExitCodes.Success);
        run.StdoutLines.Should().Contain(Info("  Config files loaded : appsettings.json, appsettings.Local.json"));
        IsCollection(PopCompilation).Should().Be(0);
        IsCollection(CustomCompilation).Should().Be(1);
    }

    private long IsCollection(string filePath) =>
        _harness.Output.ConnectionsFor(filePath).Should().ContainSingle().Subject.IsCollection;
}
