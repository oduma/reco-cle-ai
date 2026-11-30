using System.Reflection;
using Reco.Domain;
using Reco.Tests.Shared.Architecture;

namespace Reco.Domain.Tests.Architecture;

/// <summary>
/// Enforces the Zero-Dependency Rule: Reco.Domain is pure C# and depends only on the BCL.
/// </summary>
public class DomainDependencyTests
{
    private static readonly Assembly DomainAssembly = typeof(AssemblyMarker).Assembly;

    private static bool IsBcl(string assemblyName) =>
        assemblyName.StartsWith("System.", StringComparison.Ordinal)
        || assemblyName is "System" or "netstandard" or "mscorlib";

    [Fact]
    public void AssemblyMarker_LocatesTheDomainAssembly()
    {
        DomainAssembly.GetName().Name.Should().Be("Reco.Domain");
    }

    [Fact]
    public void DomainAssembly_ReferencesOnlyBaseClassLibraryAssemblies()
    {
        var nonBcl = DomainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => !IsBcl(name));

        nonBcl.Should().BeEmpty("Reco.Domain must depend on the BCL only (Zero-Dependency Rule)");
    }

    [Fact]
    public void DomainProject_HasNoPackageReferences()
    {
        ProjectFile.ForServerProject("Reco.Domain").PackageReferences
            .Should().BeEmpty("Reco.Domain must not reference any NuGet package");
    }

    [Fact]
    public void DomainProject_HasNoProjectReferences()
    {
        ProjectFile.ForServerProject("Reco.Domain").ProjectReferences
            .Should().BeEmpty("Reco.Domain must not reference any other project");
    }

    [Fact]
    public void DomainProject_HasNoFrameworkReferences()
    {
        ProjectFile.ForServerProject("Reco.Domain").FrameworkReferences
            .Should().BeEmpty("Reco.Domain must not pull in ASP.NET Core or any other shared framework");
    }

    [Fact]
    public void DomainProject_UsesThePlainDotNetSdk()
    {
        ProjectFile.ForServerProject("Reco.Domain").Sdk.Should().Be("Microsoft.NET.Sdk");
    }
}
