namespace ConCal.Tests.TestSupport;

public class RepositoryRootTests
{
    [Fact]
    public void Path_PointsToDirectoryContainingSolutionFile()
    {
        File.Exists(System.IO.Path.Combine(RepositoryRoot.Path, "Reco.sln")).Should().BeTrue();
    }

    [Fact]
    public void ConCalSourceDir_PointsToConCalProjectFolder()
    {
        RepositoryRoot.ConCalSourceDir.Should().Be(System.IO.Path.Combine(RepositoryRoot.Path, "src", "ConCal"));
        Directory.Exists(RepositoryRoot.ConCalSourceDir).Should().BeTrue();
    }

    [Fact]
    public void ConCalCsprojPath_PointsToExistingProjectFile()
    {
        RepositoryRoot.ConCalCsprojPath.Should().Be(System.IO.Path.Combine(RepositoryRoot.ConCalSourceDir, "ConCal.csproj"));
        File.Exists(RepositoryRoot.ConCalCsprojPath).Should().BeTrue();
    }

    [Fact]
    public void Find_FromNestedDirectoryInsideRepository_ReturnsRepositoryRoot()
    {
        var nested = System.IO.Path.Combine(RepositoryRoot.Path, "src", "ConCal");

        RepositoryRoot.Find(nested).Should().Be(RepositoryRoot.Path);
    }

    [Fact]
    public void Find_FromDirectoryWithNoSolutionAbove_ThrowsDirectoryNotFoundException()
    {
        var scratch = Directory.CreateTempSubdirectory("concal-reporoot-");
        var capturedPath = scratch.FullName;
        try
        {
            var act = () => RepositoryRoot.Find(capturedPath);

            act.Should().Throw<DirectoryNotFoundException>()
                .WithMessage("*Reco.sln*");
        }
        finally
        {
            Directory.Delete(capturedPath, true);
        }
    }
}
