using System.Xml.Linq;

namespace ConCal.Tests.Architecture;

/// <summary>Minimal, self-contained reader over an SDK-style <c>.csproj</c> file.</summary>
internal sealed class CsprojDocument
{
    private CsprojDocument(XDocument document)
    {
        var root = document.Root!;
        Sdk = root.Attribute("Sdk")?.Value;
        TargetFramework = FirstPropertyValue(root, "TargetFramework");
        OutputType = FirstPropertyValue(root, "OutputType");
        ProjectReferences = IncludeValues(root, "ProjectReference");
        PackageReferences = IncludeValues(root, "PackageReference");
    }

    public string? Sdk { get; }

    public string? TargetFramework { get; }

    public string? OutputType { get; }

    public IReadOnlyList<string> ProjectReferences { get; }

    public IReadOnlyList<string> PackageReferences { get; }

    public static CsprojDocument Load(string path) => new(XDocument.Load(path));

    public static CsprojDocument Parse(string xml) => new(XDocument.Parse(xml));

    private static string? FirstPropertyValue(XElement root, string name) =>
        root.Elements("PropertyGroup").Elements(name).Select(e => e.Value.Trim()).FirstOrDefault();

    private static List<string> IncludeValues(XElement root, string itemName) =>
        root.Elements("ItemGroup").Elements(itemName)
            .Select(e => e.Attribute("Include")?.Value)
            .OfType<string>()
            .ToList();
}
