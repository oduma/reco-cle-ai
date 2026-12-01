// -----------------------------------------------------------------------------
// Contract under test (Sub-Issue #32, Epic #6): the port interfaces of every
// bounded context live in `Reco.Application.<Context>.Abstractions`, are pure
// interfaces, take a trailing `CancellationToken cancellationToken = default` on
// every async method, and never leak HTTP/EF Core/Reco.Api types (FR-4.3).
// -----------------------------------------------------------------------------
using System.Reflection;
using Reco.Application.LibraryIntegration.Abstractions;
using Reco.Application.Recommendations.Abstractions;
using Reco.Application.SessionHistory.Abstractions;

namespace Reco.Application.Tests.Ports;

public class PortContractTests
{
    private static readonly Assembly ApplicationAssembly = typeof(AssemblyMarker).Assembly;

    private static readonly string[] ForbiddenAssemblyPrefixes =
    [
        "Reco.Api",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "System.Net.Http",
    ];

    public static readonly string[] BoundedContexts =
    [
        "SettingsAndPrompts",
        "MusicalDiary",
        "SessionHistory",
        "Recommendations",
        "LibraryIntegration",
    ];

    private static IEnumerable<Type> AbstractionTypes() =>
        ApplicationAssembly.GetTypes()
            .Where(t => t.Namespace?.EndsWith(".Abstractions", StringComparison.Ordinal) == true)
            .Where(t => !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false))
            .OrderBy(t => t.FullName, StringComparer.Ordinal);

    public static TheoryData<Type> AbstractionTypeData()
    {
        var data = new TheoryData<Type>();
        foreach (var type in AbstractionTypes())
        {
            data.Add(type);
        }

        return data;
    }

    public static TheoryData<string> BoundedContextData()
    {
        var data = new TheoryData<string>();
        foreach (var context in BoundedContexts)
        {
            data.Add(context);
        }

        return data;
    }

    [Fact]
    public void AbstractionTypes_AreDiscoveredByReflection()
    {
        AbstractionTypes().Should().NotBeEmpty();
    }

    [Theory]
    [MemberData(nameof(BoundedContextData))]
    public void EachBoundedContext_HasAnAbstractionsNamespaceWithAnInterface(string context)
    {
        var ns = $"Reco.Application.{context}.Abstractions";

        ApplicationAssembly.GetTypes()
            .Where(t => t.Namespace == ns && t.IsInterface)
            .Should().NotBeEmpty($"bounded context {context} must expose at least one port in {ns}");
    }

    [Theory]
    [MemberData(nameof(AbstractionTypeData))]
    public void EveryAbstractionType_IsAPublicInterface(Type port)
    {
        port.IsInterface.Should().BeTrue($"{port.FullName} lives in an Abstractions namespace");
        port.IsPublic.Should().BeTrue($"{port.FullName} is a port consumed by other layers");
    }

    [Theory]
    [MemberData(nameof(AbstractionTypeData))]
    public void EveryAsyncMethod_EndsWithADefaultedCancellationToken(Type port)
    {
        var asyncMethods = port.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => IsAwaitable(m.ReturnType));

        foreach (var method in asyncMethods)
        {
            var last = method.GetParameters().LastOrDefault();
            last.Should().NotBeNull($"{port.Name}.{method.Name} must accept a CancellationToken");
            last!.ParameterType.Should().Be(typeof(CancellationToken), $"{port.Name}.{method.Name} must end with a CancellationToken");
            last.Name.Should().Be("cancellationToken", $"{port.Name}.{method.Name} follows the naming convention");
            last.HasDefaultValue.Should().BeTrue($"{port.Name}.{method.Name} must default its CancellationToken");
        }
    }

    [Theory]
    [MemberData(nameof(AbstractionTypeData))]
    public void NoSignature_ReferencesAForbiddenAssembly(Type port)
    {
        var offenders = SignatureTypes(port)
            .SelectMany(Flatten)
            .Where(IsForbidden)
            .Select(t => t.FullName ?? t.Name)
            .Distinct()
            .ToList();

        offenders.Should().BeEmpty($"{port.FullName} must only use Domain types, Application models and BCL types");
    }

    [Fact]
    public void ForbiddenTypeDetection_FindsTypesNestedInGenericArguments()
    {
        // Guards the guard: a forbidden type buried in generics must be detected.
        var nested = typeof(Task<IReadOnlyList<KeyValuePair<string, System.Net.Http.HttpClient[]>>>);

        Flatten(nested).Where(IsForbidden).Should().ContainSingle()
            .Which.Should().Be(typeof(System.Net.Http.HttpClient));
    }

    [Fact]
    public void ForbiddenTypeDetection_IgnoresBclAndDomainTypes()
    {
        var allowed = typeof(Task<IReadOnlyList<Reco.Domain.Recommendations.TrackIdentity>?>);

        Flatten(allowed).Where(IsForbidden).Should().BeEmpty();
    }

    [Theory]
    [InlineData(typeof(IGeminiGateway))]
    [InlineData(typeof(IOllamaGateway))]
    public void ProviderGateways_AreLlmGateways(Type gateway)
    {
        gateway.Should().BeAssignableTo<ILlmGateway>();
    }

    [Fact]
    public void ProviderGateways_AreMarkerInterfacesOnly()
    {
        typeof(IGeminiGateway).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Should().BeEmpty();
        typeof(IOllamaGateway).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Should().BeEmpty();
    }

    [Fact]
    public void RecommendationHistory_IsSegregatedFromSessionHistory()
    {
        typeof(IRecommendationHistoryRepository).IsAssignableFrom(typeof(ISessionHistoryRepository))
            .Should().BeFalse();
        typeof(ISessionHistoryRepository).IsAssignableFrom(typeof(IRecommendationHistoryRepository))
            .Should().BeFalse();
    }

    private static bool IsAwaitable(Type type) =>
        type == typeof(Task)
        || type == typeof(ValueTask)
        || (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(Task<>)
                                   || type.GetGenericTypeDefinition() == typeof(ValueTask<>)));

    private static IEnumerable<Type> SignatureTypes(Type port)
    {
        foreach (var baseInterface in port.GetInterfaces())
        {
            yield return baseInterface;
        }

        foreach (var method in port.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            yield return method.ReturnType;

            foreach (var parameter in method.GetParameters())
            {
                yield return parameter.ParameterType;
            }

            if (method.IsGenericMethodDefinition)
            {
                foreach (var argument in method.GetGenericArguments())
                {
                    foreach (var constraint in argument.GetGenericParameterConstraints())
                    {
                        yield return constraint;
                    }
                }
            }
        }

        foreach (var property in port.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            yield return property.PropertyType;
        }
    }

    private static IEnumerable<Type> Flatten(Type type)
    {
        if (type.IsGenericParameter)
        {
            yield break;
        }

        if (type.HasElementType)
        {
            foreach (var inner in Flatten(type.GetElementType()!))
            {
                yield return inner;
            }

            yield break;
        }

        yield return type;

        if (type.IsGenericType)
        {
            foreach (var argument in type.GetGenericArguments())
            {
                foreach (var inner in Flatten(argument))
                {
                    yield return inner;
                }
            }
        }
    }

    private static bool IsForbidden(Type type)
    {
        var assemblyName = type.Assembly.GetName().Name ?? string.Empty;
        return ForbiddenAssemblyPrefixes.Any(prefix => assemblyName.StartsWith(prefix, StringComparison.Ordinal));
    }
}
