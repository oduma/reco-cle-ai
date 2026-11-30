using System.Xml.Linq;

namespace Reco.Tests.Shared.Architecture;

/// <summary>
/// Reads the declared references of a production <c>.csproj</c> so architecture tests can
/// assert on the project graph itself (the C# compiler drops unused assembly references,
/// so inspecting only the compiled assembly would miss a forbidden but not-yet-used reference).
/// Linked into each architecture test project.
/// </summary>
internal sealed class ProjectFile
{
    private readonly XDocument _document;

    private ProjectFile(string path)
    {
        Path = path;
        _document = XDocument.Load(path);
    }

    public string Path { get; }

    /// <summary>Loads <c>src/server/{projectName}/{projectName}.csproj</c> from the repository root.</summary>
    public static ProjectFile ForServerProject(string projectName) =>
        new(System.IO.Path.Combine(FindRepositoryRoot(), "src", "server", projectName, $"{projectName}.csproj"));

    public IReadOnlyList<(string Include, string? Version)> PackageReferences =>
        Items("PackageReference")
            .Select(e => ((string)e.Attribute("Include")!, (string?)e.Attribute("Version") ?? (string?)e.Element("Version")))
            .ToList();

    /// <summary>File names (without extension) of every referenced project.</summary>
    public IReadOnlyList<string> ProjectReferences =>
        Items("ProjectReference")
            .Select(e => System.IO.Path.GetFileNameWithoutExtension(((string)e.Attribute("Include")!).Replace('\\', '/')))
            .ToList();

    public IReadOnlyList<string> FrameworkReferences =>
        Items("FrameworkReference").Select(e => (string)e.Attribute("Include")!).ToList();

    public string Sdk => (string?)_document.Root!.Attribute("Sdk") ?? string.Empty;

    private IEnumerable<XElement> Items(string itemName) =>
        _document.Descendants().Where(e => e.Name.LocalName == itemName);

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(System.IO.Path.Combine(directory.FullName, "Reco.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException($"Could not locate Reco.sln above '{AppContext.BaseDirectory}'.");
    }
}
