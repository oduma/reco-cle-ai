namespace ConCal.Tests.Architecture;

/// <summary>Proves <see cref="CsprojDocument"/> reads project metadata correctly from in-memory XML.</summary>
public class CsprojDocumentTests
{
    [Fact]
    public void Parse_ReadsAllExposedProperties()
    {
        const string xml = """
            <Project Sdk="Microsoft.NET.Sdk.Web">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Pkg.One" Version="1.0.0" />
                <PackageReference Include="Pkg.Two" Version="2.0.0" />
                <ProjectReference Include="..\Other\Other.csproj" />
              </ItemGroup>
            </Project>
            """;

        var doc = CsprojDocument.Parse(xml);

        doc.Sdk.Should().Be("Microsoft.NET.Sdk.Web");
        doc.OutputType.Should().Be("Exe");
        doc.TargetFramework.Should().Be("net10.0");
        doc.PackageReferences.Should().Equal("Pkg.One", "Pkg.Two");
        doc.ProjectReferences.Should().Equal(@"..\Other\Other.csproj");
    }

    [Fact]
    public void Parse_MissingValues_ReturnsNullAndEmptyLists()
    {
        var doc = CsprojDocument.Parse("<Project><ItemGroup><PackageReference Update=\"X\" /></ItemGroup></Project>");

        doc.Sdk.Should().BeNull();
        doc.OutputType.Should().BeNull();
        doc.TargetFramework.Should().BeNull();
        doc.PackageReferences.Should().BeEmpty("an Update-only item is not a reference");
        doc.ProjectReferences.Should().BeEmpty();
    }
}
