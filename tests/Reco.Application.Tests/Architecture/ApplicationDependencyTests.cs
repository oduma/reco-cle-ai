using System.Reflection;
using Reco.Application;
using Reco.Tests.Shared.Architecture;

namespace Reco.Application.Tests.Architecture;

/// <summary>
/// Enforces that Reco.Application depends only on the BCL, Reco.Domain, MediatR 12.x
/// and Microsoft.Extensions.DependencyInjection.Abstractions.
/// </summary>
public class ApplicationDependencyTests
{
    private static readonly Assembly ApplicationAssembly = typeof(AssemblyMarker).Assembly;

    private static readonly string[] AllowedAssemblies =
    [
        "Reco.Domain",
        "MediatR",
        "MediatR.Contracts",
        "Microsoft.Extensions.DependencyInjection.Abstractions",
    ];

    private static readonly string[] AllowedPackages =
    [
        "MediatR",
        "Microsoft.Extensions.DependencyInjection.Abstractions",
    ];

    private static readonly string[] ForbiddenPrefixes =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.Data.Sqlite",
        "Microsoft.AspNetCore",
        "Reco.Infrastructure",
        "Reco.Api",
    ];

    private static readonly ProjectFile Project = ProjectFile.ForServerProject("Reco.Application");

    private static bool IsBcl(string assemblyName) =>
        assemblyName.StartsWith("System.", StringComparison.Ordinal)
        || assemblyName is "System" or "netstandard" or "mscorlib";

    private static bool IsForbidden(string name) =>
        ForbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    [Fact]
    public void AssemblyMarker_LocatesTheApplicationAssembly()
    {
        ApplicationAssembly.GetName().Name.Should().Be("Reco.Application");
    }

    [Fact]
    public void ApplicationAssembly_ReferencesOnlyAllowedAssemblies()
    {
        var disallowed = ApplicationAssembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => !IsBcl(name) && !AllowedAssemblies.Contains(name));

        disallowed.Should().BeEmpty();
    }

    [Fact]
    public void ApplicationAssembly_DoesNotReferenceForbiddenAssemblies()
    {
        ApplicationAssembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(IsForbidden)
            .Should().BeEmpty();
    }

    [Fact]
    public void ApplicationProject_ReferencesOnlyAllowedPackages()
    {
        Project.PackageReferences.Select(p => p.Include)
            .Where(include => !AllowedPackages.Contains(include))
            .Should().BeEmpty();
    }

    [Fact]
    public void ApplicationProject_DoesNotReferenceForbiddenPackagesOrProjects()
    {
        Project.PackageReferences.Select(p => p.Include)
            .Concat(Project.ProjectReferences)
            .Concat(Project.FrameworkReferences)
            .Where(IsForbidden)
            .Should().BeEmpty();
    }

    [Fact]
    public void ApplicationProject_ReferencesOnlyTheDomainProject()
    {
        Project.ProjectReferences.Should().Equal("Reco.Domain");
    }

    [Fact]
    public void ApplicationProject_HasNoFrameworkReferences()
    {
        Project.FrameworkReferences.Should().BeEmpty();
    }

    [Fact]
    public void ApplicationProject_PinsMediatRToMajorVersion12()
    {
        var mediatR = Project.PackageReferences.Should().ContainSingle(p => p.Include == "MediatR").Which;

        mediatR.Version.Should().StartWith("12.", "MediatR v13+ is not Apache-2.0 licensed");
    }

    [Fact]
    public void ApplicationAssembly_WhenMediatRIsLoaded_ItIsMajorVersion12()
    {
        var mediatR = ApplicationAssembly.GetReferencedAssemblies()
            .Where(a => a.Name == "MediatR")
            .Select(a => a.Version!.Major)
            .Where(major => major != 12);

        mediatR.Should().BeEmpty("MediatR v13+ is not Apache-2.0 licensed");
    }
}
