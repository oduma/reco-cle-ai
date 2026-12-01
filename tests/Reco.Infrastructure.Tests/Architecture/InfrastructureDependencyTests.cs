using System.Reflection;
using Reco.Infrastructure;
using Reco.Tests.Shared.Architecture;

namespace Reco.Infrastructure.Tests.Architecture;

/// <summary>
/// Enforces that Reco.Infrastructure never depends on ASP.NET Core or on the Reco.Api host.
/// </summary>
public class InfrastructureDependencyTests
{
    private static readonly Assembly InfrastructureAssembly = typeof(AssemblyMarker).Assembly;

    private static readonly ProjectFile Project = ProjectFile.ForServerProject("Reco.Infrastructure");

    private static bool IsForbidden(string name) =>
        name.StartsWith("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Reco.Api", StringComparison.OrdinalIgnoreCase);

    [Fact]
    public void AssemblyMarker_LocatesTheInfrastructureAssembly()
    {
        InfrastructureAssembly.GetName().Name.Should().Be("Reco.Infrastructure");
    }

    [Fact]
    public void InfrastructureAssembly_DoesNotReferenceAspNetCoreOrApi()
    {
        InfrastructureAssembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(IsForbidden)
            .Should().BeEmpty();
    }

    [Fact]
    public void InfrastructureProject_DoesNotReferenceAspNetCoreOrApi()
    {
        Project.PackageReferences.Select(p => p.Include)
            .Concat(Project.ProjectReferences)
            .Concat(Project.FrameworkReferences)
            .Where(IsForbidden)
            .Should().BeEmpty();
    }

    [Fact]
    public void InfrastructureProject_UsesThePlainDotNetSdk()
    {
        Project.Sdk.Should().Be("Microsoft.NET.Sdk", "the Web SDK would implicitly pull in ASP.NET Core");
    }

    [Fact]
    public void InfrastructureProject_ReferencesOnlyTheApplicationProject()
    {
        Project.ProjectReferences.Should().Equal("Reco.Application");
    }
}
