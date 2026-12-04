using ConCal.Tests.Architecture;
using ConCal.Tests.TestSupport;

namespace ConCal.Tests.Llm.Gateway;

/// <summary>
/// Issue #121 / Epic #96 FR-1.4 and the stabilization gate: nothing under <c>src/ConCal/Llm/**</c> logs or writes
/// prompts, headers or bodies to the console or debugger.
/// </summary>
public class LlmSourceHygieneTests
{
    private static readonly string[] LoggingTokens = ["ILogger", "Console.", "Debug.Write", "Trace.Write"];

    private static string LlmSourceDir => Path.Combine(RepositoryRoot.ConCalSourceDir, "Llm");

    [Fact]
    public void LlmSources_ContainNoLoggingOrConsoleOutput()
    {
        var violations = SourceScanner.ScanDirectory(LlmSourceDir, LoggingTokens, RepositoryRoot.Path);

        violations.Should().BeEmpty(
            "the LLM layer must never log prompts, headers or bodies; offending files: {0}",
            SourceScanner.Describe(violations));
    }

    [Fact]
    public void LlmSourceScan_IsNotVacuous()
    {
        SourceScanner.EnumerateSourceFiles(LlmSourceDir)
            .Select(Path.GetFileName)
            .Should().Contain(["ConCalLlmGateway.cs", "ConCalLlmServiceCollectionExtensions.cs"]);
    }
}
