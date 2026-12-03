namespace ConCal.Tests.TestSupport;

/// <summary>Locates the repository root (the directory containing <c>Reco.sln</c>) for file-based tests.</summary>
internal static class RepositoryRoot
{
    private const string SolutionFileName = "Reco.sln";

    private static readonly Lazy<string> Root = new(() => Find(AppContext.BaseDirectory));

    public static string Path => Root.Value;

    public static string ConCalSourceDir => System.IO.Path.Combine(Path, "src", "ConCal");

    public static string ConCalCsprojPath => System.IO.Path.Combine(ConCalSourceDir, "ConCal.csproj");

    internal static string Find(string startDirectory)
    {
        for (var dir = new DirectoryInfo(startDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(System.IO.Path.Combine(dir.FullName, SolutionFileName)))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            $"Could not locate '{SolutionFileName}' in '{startDirectory}' or any parent directory.");
    }
}
