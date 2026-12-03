using ConCal.Tests.TestSupport;

namespace ConCal.Tests.Architecture;

/// <summary>
/// Static-source guardrails for ConCal (Epic #94 FR-2 / AC-3, design decision D6).
/// Only <c>src/ConCal/**</c> is scanned, so the forbidden tokens appearing as literals in this
/// test project are intentional and harmless.
/// </summary>
public class SourceGuardrailTests
{
    internal static readonly string[] RegexTokens = ["System.Text.RegularExpressions", "Regex"];

    internal static readonly string[] CoverageExclusionTokens = ["ExcludeFromCodeCoverage"];

    internal static readonly string[] DelimiterSplittingTokens =
        [".Split(", "\"feat.", "\"feat ", "\"ft.", "\"vs.", "\" & \"", "\" x \""];

    private static string DomainDir => Path.Combine(RepositoryRoot.ConCalSourceDir, "Domain");

    [Fact]
    public void ConCalSources_DoNotUseRegex()
    {
        var violations = SourceScanner.ScanDirectory(RepositoryRoot.ConCalSourceDir, RegexTokens, RepositoryRoot.Path);

        violations.Should().BeEmpty(
            "ConCal must not use regular expressions; offending files: {0}",
            SourceScanner.Describe(violations));
    }

    [Fact]
    public void ConCalSources_DoNotExcludeCodeFromCoverage()
    {
        var violations = SourceScanner.ScanDirectory(RepositoryRoot.ConCalSourceDir, CoverageExclusionTokens, RepositoryRoot.Path);

        violations.Should().BeEmpty(
            "ConCal must not opt out of coverage; offending files: {0}",
            SourceScanner.Describe(violations));
    }

    [Fact]
    public void ConCalDomainSources_DoNotSplitArtistsOnDelimiters()
    {
        // A missing or empty Domain/ folder yields no files and therefore passes.
        var violations = SourceScanner.ScanDirectory(DomainDir, DelimiterSplittingTokens, RepositoryRoot.Path);

        violations.Should().BeEmpty(
            "artist decomposition must come only from cached LLM output; offending files: {0}",
            SourceScanner.Describe(violations));
    }

    [Fact]
    public void ConCalSourceScan_FindsAtLeastProgramCs()
    {
        // Guards against a vacuous scan (e.g. a wrong root path).
        SourceScanner.EnumerateSourceFiles(RepositoryRoot.ConCalSourceDir)
            .Should().Contain(f => Path.GetFileName(f) == "Program.cs");
    }
}

/// <summary>Negative-path proof that <see cref="SourceScanner"/> actually detects violations.</summary>
public class SourceScannerTests : IDisposable
{
    private readonly string _tempRoot =
        Path.Combine(Path.GetTempPath(), "concal-scanner-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Theory]
    [InlineData("var r = new Regex(\"x\");", "Regex")]
    [InlineData("using System.Text.RegularExpressions;", "System.Text.RegularExpressions")]
    public void FindTokens_DetectsRegexUsage(string source, string expectedToken)
    {
        SourceScanner.FindTokens(source, SourceGuardrailTests.RegexTokens).Should().Contain(expectedToken);
    }

    [Fact]
    public void FindTokens_DetectsCoverageExclusion()
    {
        SourceScanner.FindTokens("[ExcludeFromCodeCoverage] class C {}", SourceGuardrailTests.CoverageExclusionTokens)
            .Should().Equal("ExcludeFromCodeCoverage");
    }

    [Theory]
    [InlineData("a.Split(\",\")", ".Split(")]
    [InlineData("name.Contains(\"feat.\")", "\"feat.")]
    [InlineData("name.IndexOf(\"feat \")", "\"feat ")]
    [InlineData("var s = \"ft. \";", "\"ft.")]
    [InlineData("var s = \"vs. \";", "\"vs.")]
    [InlineData("name.IndexOf(\" & \")", "\" & \"")]
    [InlineData("name.IndexOf(\" x \")", "\" x \"")]
    public void FindTokens_DetectsDelimiterSplitting(string source, string expectedToken)
    {
        SourceScanner.FindTokens(source, SourceGuardrailTests.DelimiterSplittingTokens).Should().Contain(expectedToken);
    }

    [Theory]
    [InlineData("var dir = path[..path.LastIndexOf('/')];")]
    [InlineData("if (char.IsPunctuation(c)) { continue; }")]
    [InlineData("var text = \"Rock & Roll\";")]
    [InlineData("private const string FeaturedArtistValue = \"featured artist\";")]
    public void FindTokens_AllowsPathParsingAndPunctuationHandling(string source)
    {
        SourceScanner.FindTokens(source, SourceGuardrailTests.DelimiterSplittingTokens).Should().BeEmpty();
    }

    [Fact]
    public void FindTokens_IsCaseSensitive()
    {
        SourceScanner.FindTokens("var regex = 1;", ["Regex"]).Should().BeEmpty();
    }

    [Fact]
    public void EnumerateSourceFiles_MissingDirectory_ReturnsEmpty()
    {
        SourceScanner.EnumerateSourceFiles(Path.Combine(_tempRoot, "does-not-exist")).Should().BeEmpty();
    }

    [Fact]
    public void EnumerateSourceFiles_EmptyDirectory_ReturnsEmpty()
    {
        Directory.CreateDirectory(_tempRoot);

        SourceScanner.EnumerateSourceFiles(_tempRoot).Should().BeEmpty();
    }

    [Fact]
    public void EnumerateSourceFiles_RecursesAndExcludesBinAndObj()
    {
        Write("Program.cs", "class P {}");
        Write(Path.Combine("Domain", "Nested", "Artist.cs"), "class A {}");
        Write(Path.Combine("bin", "Debug", "Generated.cs"), "class G {}");
        Write(Path.Combine("obj", "Release", "AssemblyInfo.cs"), "class I {}");
        Write("notes.txt", "Regex");

        var files = SourceScanner.EnumerateSourceFiles(_tempRoot).Select(Path.GetFileName);

        files.Should().BeEquivalentTo("Program.cs", "Artist.cs");
    }

    [Fact]
    public void EnumerateSourceFiles_DoesNotExcludeFoldersMerelyContainingBinOrObj()
    {
        Write(Path.Combine("Binary", "Reader.cs"), "class R {}");
        Write(Path.Combine("Objects", "Thing.cs"), "class T {}");

        SourceScanner.EnumerateSourceFiles(_tempRoot).Select(Path.GetFileName)
            .Should().BeEquivalentTo("Reader.cs", "Thing.cs");
    }

    [Fact]
    public void ScanDirectory_ReportsOffendingFileAndToken()
    {
        Write(Path.Combine("Domain", "Bad.cs"), "using System.Text.RegularExpressions;\nvar p = a.Split(',');");
        Write(Path.Combine("Domain", "Good.cs"), "class Good {}");
        Write(Path.Combine("bin", "Bad.cs"), "a.Split(',')");

        var violations = SourceScanner.ScanDirectory(_tempRoot, [".Split(", "Regex", "RegularExpressions"]);

        violations.Should().BeEquivalentTo(
        [
            new SourceViolation(Path.Combine("Domain", "Bad.cs"), ".Split("),
            new SourceViolation(Path.Combine("Domain", "Bad.cs"), "RegularExpressions"),
        ]);
        SourceScanner.Describe(violations).Should()
            .Contain(Path.Combine("Domain", "Bad.cs") + ": '.Split('")
            .And.Contain(Path.Combine("Domain", "Bad.cs") + ": 'RegularExpressions'");
    }

    [Fact]
    public void ScanDirectory_ReportsPathsRelativeToRequestedRoot()
    {
        Write(Path.Combine("src", "Domain", "Bad.cs"), "a.Split(',')");

        SourceScanner.ScanDirectory(Path.Combine(_tempRoot, "src", "Domain"), [".Split("], _tempRoot)
            .Should().Equal(new SourceViolation(Path.Combine("src", "Domain", "Bad.cs"), ".Split("));
    }

    [Fact]
    public void ScanDirectory_MissingDirectory_ReturnsNoViolations()
    {
        SourceScanner.ScanDirectory(Path.Combine(_tempRoot, "Domain"), [".Split("]).Should().BeEmpty();
    }

    [Fact]
    public void Describe_NoViolations_ReturnsNone()
    {
        SourceScanner.Describe([]).Should().Be("(none)");
    }

    private void Write(string relativePath, string content)
    {
        var fullPath = Path.Combine(_tempRoot, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
    }
}
