using System.Reflection;

namespace ConCal.Tests.Abstractions;

/// <summary>Expected shape of one interface method, used by the reflection contract tripwire.</summary>
internal sealed record ContractSignature(string Name, Type ReturnType, params (Type Type, string Name)[] Parameters)
{
    public static void AssertInterfaceMatches(Type interfaceType, params ContractSignature[] expected)
    {
        interfaceType.IsInterface.Should().BeTrue($"{interfaceType.Name} must be an interface");
        interfaceType.IsPublic.Should().BeTrue($"{interfaceType.Name} must be public");
        interfaceType.Namespace.Should().Be("ConCal.Abstractions");
        interfaceType.IsGenericTypeDefinition.Should().BeFalse();
        interfaceType.GetInterfaces().Should().BeEmpty($"{interfaceType.Name} must not inherit other interfaces");

        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        interfaceType.GetProperties(all).Should().BeEmpty($"{interfaceType.Name} must declare no properties");
        interfaceType.GetEvents(all).Should().BeEmpty($"{interfaceType.Name} must declare no events");
        interfaceType.GetFields(all).Should().BeEmpty($"{interfaceType.Name} must declare no fields");

        var methods = interfaceType.GetMethods(all);
        methods.Select(m => m.Name).Should().BeEquivalentTo(
            expected.Select(e => e.Name),
            $"{interfaceType.Name} must declare exactly the frozen method set");

        foreach (var signature in expected)
        {
            var method = methods.Single(m => m.Name == signature.Name);
            signature.AssertMatches(interfaceType, method);
        }
    }

    private void AssertMatches(Type interfaceType, MethodInfo method)
    {
        var where = $"{interfaceType.Name}.{Name}";

        method.IsStatic.Should().BeFalse($"{where} must be an instance member");
        method.IsAbstract.Should().BeTrue($"{where} must have no default implementation");
        method.IsGenericMethodDefinition.Should().BeFalse($"{where} must not be generic");
        method.ReturnType.Should().Be(ReturnType, $"{where} return type is frozen");

        var actual = method.GetParameters();
        actual.Select(p => (p.ParameterType, p.Name!)).Should().Equal(
            Parameters.Select(p => (p.Type, p.Name)),
            $"{where} parameter types and names are frozen, in order");

        actual.Should().NotBeEmpty($"{where} must accept a CancellationToken");
        foreach (var parameter in actual)
        {
            parameter.IsOut.Should().BeFalse($"{where}.{parameter.Name} must not be out");
            parameter.ParameterType.IsByRef.Should().BeFalse($"{where}.{parameter.Name} must not be by-ref");
        }

        var last = actual[^1];
        last.ParameterType.Should().Be(typeof(CancellationToken), $"{where} last parameter must be CancellationToken");
        last.Name.Should().Be("cancellationToken");
        last.HasDefaultValue.Should().BeTrue($"{where}.cancellationToken must default");
        last.IsOptional.Should().BeTrue($"{where}.cancellationToken must be optional");

        foreach (var parameter in actual[..^1])
        {
            parameter.HasDefaultValue.Should().BeFalse($"{where}.{parameter.Name} must be required");
        }
    }
}
