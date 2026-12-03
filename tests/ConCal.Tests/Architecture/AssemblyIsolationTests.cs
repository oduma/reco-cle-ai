namespace ConCal.Tests.Architecture;

/// <summary>Proves the compiled ConCal assembly does not bind to Reasonic or ASP.NET Core (Epic #94 FR-2 / AC-3).</summary>
public class AssemblyIsolationTests
{
    [Fact]
    public void ConCalAssembly_DoesNotReferenceRecoOrAspNetCore()
    {
        var referenced = typeof(ConCal.Program).Assembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        referenced.Should().NotBeEmpty("the reflection probe must observe at least the runtime references");
        referenced
            .Where(n => n.StartsWith("Reco.", StringComparison.Ordinal)
                        || n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal))
            .Should().BeEmpty("ConCal must stay isolated from Reasonic and ASP.NET Core");
    }
}
