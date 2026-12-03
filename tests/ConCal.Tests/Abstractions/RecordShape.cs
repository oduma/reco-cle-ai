namespace ConCal.Tests.Abstractions;

/// <summary>Asserts a contract record is public, sealed, and has exactly the frozen positional constructor.</summary>
internal static class RecordShape
{
    public static void AssertPositional(Type recordType, params (Type Type, string Name)[] parameters)
    {
        recordType.IsPublic.Should().BeTrue($"{recordType.Name} must be public");
        recordType.IsSealed.Should().BeTrue($"{recordType.Name} must be sealed");
        recordType.IsClass.Should().BeTrue($"{recordType.Name} must be a record class");
        recordType.Namespace.Should().Be("ConCal.Abstractions");
        recordType.GetMethod("<Clone>$").Should().NotBeNull($"{recordType.Name} must be a record");

        var constructors = recordType.GetConstructors();
        constructors.Should().ContainSingle($"{recordType.Name} must expose only its positional constructor");
        constructors[0].GetParameters().Select(p => (p.ParameterType, p.Name!)).Should().Equal(
            parameters.Select(p => (p.Type, p.Name)),
            $"{recordType.Name} positional parameters are frozen");

        foreach (var (type, name) in parameters)
        {
            var property = recordType.GetProperty(name);
            property.Should().NotBeNull($"{recordType.Name}.{name} must be a property");
            property!.PropertyType.Should().Be(type);
        }
    }
}
