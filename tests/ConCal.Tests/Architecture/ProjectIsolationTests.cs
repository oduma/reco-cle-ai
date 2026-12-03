using ConCal.Tests.TestSupport;

namespace ConCal.Tests.Architecture;

/// <summary>Proves ConCal and Reasonic are isolated at the project-file level (Epic #94 FR-2 / AC-3).</summary>
public class ProjectIsolationTests
{
    private const int MinimumProjectsPerKind = 4;

    private static readonly CsprojDocument ConCal = CsprojDocument.Load(RepositoryRoot.ConCalCsprojPath);

    [Fact]
    public void ConCal_UsesPlainNetSdk()
    {
        ConCal.Sdk.Should().Be("Microsoft.NET.Sdk");
    }

    [Fact]
    public void ConCal_TargetsNet10()
    {
        ConCal.TargetFramework.Should().Be("net10.0");
    }

    [Fact]
    public void ConCal_IsAnExecutable()
    {
        ConCal.OutputType.Should().Be("Exe");
    }

    [Fact]
    public void ConCal_HasNoProjectReferences()
    {
        ConCal.ProjectReferences.Should().BeEmpty(
            "ConCal must not reference any other project; found: {0}",
            string.Join(", ", ConCal.ProjectReferences));
    }

    [Fact]
    public void ConCal_HasNoAspNetCorePackages()
    {
        ConCal.PackageReferences
            .Where(p => p.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase))
            .Should().BeEmpty("ConCal is a console app and must not depend on ASP.NET Core");
    }

    [Fact]
    public void ConCalTests_ReferencesOnlyConCal()
    {
        var testProject = CsprojDocument.Load(
            Path.Combine(RepositoryRoot.Path, "tests", "ConCal.Tests", "ConCal.Tests.csproj"));

        testProject.ProjectReferences.Should().ContainSingle()
            .Which.Should().EndWith(@"src\ConCal\ConCal.csproj");
    }

    public static TheoryData<string> RecoServerProjects() => Discover("src", "server");

    public static TheoryData<string> RecoTestProjects() => Discover("tests");

    [Fact]
    public void Discovery_FindsEnoughRecoServerProjects()
    {
        RecoServerProjects().Count.Should().BeGreaterThanOrEqualTo(MinimumProjectsPerKind);
    }

    [Fact]
    public void Discovery_FindsEnoughRecoTestProjects()
    {
        RecoTestProjects().Count.Should().BeGreaterThanOrEqualTo(MinimumProjectsPerKind);
    }

    [Theory]
    [MemberData(nameof(RecoServerProjects))]
    [MemberData(nameof(RecoTestProjects))]
    public void RecoProject_DoesNotReferenceConCal(string relativeCsprojPath)
    {
        var project = CsprojDocument.Load(Path.Combine(RepositoryRoot.Path, relativeCsprojPath));

        project.ProjectReferences
            .Where(r => r.Contains("ConCal", StringComparison.OrdinalIgnoreCase))
            .Should().BeEmpty("{0} must not reference ConCal", relativeCsprojPath);
    }

    /// <summary>Finds <c>&lt;base&gt;/Reco.*/Reco.*.csproj</c> and returns repository-relative paths.</summary>
    private static TheoryData<string> Discover(params string[] baseSegments)
    {
        var baseDir = Path.Combine([RepositoryRoot.Path, .. baseSegments]);
        var data = new TheoryData<string>();

        foreach (var projectDir in Directory.EnumerateDirectories(baseDir, "Reco.*").Order(StringComparer.Ordinal))
        {
            foreach (var csproj in Directory.EnumerateFiles(projectDir, "Reco.*.csproj").Order(StringComparer.Ordinal))
            {
                data.Add(Path.GetRelativePath(RepositoryRoot.Path, csproj));
            }
        }

        return data;
    }
}
