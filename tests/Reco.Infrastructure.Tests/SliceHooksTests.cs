// ─────────────────────────────────────────────────────────────────────────────
// Contract (Sub-Issue #34, Epic #6) - the 6 zero-collision per-slice DI hooks.
//
// Each hook lives in its own file, is an `internal static` extension method on an
// `internal static` class, has the exact signature
//
//     internal static IServiceCollection AddXxxInfrastructure(
//         this IServiceCollection services, IConfiguration configuration)
//
// and, in Phase 2, returns `services` unchanged (registers nothing). Phase 3 Epics
// replace the "registers nothing" assertion with their own registrations.
//
//   Reco.Infrastructure.SettingsAndPrompts.SettingsAndPromptsServiceCollectionExtensions
//       .AddSettingsAndPromptsInfrastructure        (Phase 3A #2)
//   Reco.Infrastructure.MusicalDiary.MusicalDiaryServiceCollectionExtensions
//       .AddMusicalDiaryInfrastructure              (Phase 3A #2)
//   Reco.Infrastructure.Recommendations.RecommendationsServiceCollectionExtensions
//       .AddRecommendationsInfrastructure           (Phase 3B #3)
//   Reco.Infrastructure.SessionHistory.SessionHistoryServiceCollectionExtensions
//       .AddSessionHistoryInfrastructure            (Phase 3B #3)
//   Reco.Infrastructure.LibraryIntegration.LibraryIntegrationServiceCollectionExtensions
//       .AddLibraryIntegrationInfrastructure        (Phase 3B #3)
//   Reco.Infrastructure.LibraryIntegration.EnvironmentalContextServiceCollectionExtensions
//       .AddEnvironmentalContextInfrastructure      (Phase 3C #4)
//
// DependencyInjection.AddInfrastructure must call all 6.
//
// How the "AddInfrastructure calls every hook" wiring is proven:
//   Because the Phase 2 hooks register nothing, a registration-count assertion cannot
//   tell "called" from "not called", and coverage cannot either (SliceHooksTests calls
//   the hooks directly, so they are covered even if AddInfrastructure forgets one).
//   Instead we scan AddInfrastructure's IL for a `call` (opcode 0x28) whose 4-byte
//   metadata token is the hook's MethodDef token. Hooks are static methods in the same
//   module, so the C# compiler always emits exactly `call <MethodDef token>`; the JIT
//   inlining does not alter IL. False positives require a byte sequence 0x28 + that
//   exact token inside an unrelated operand, which is practically impossible.
//   (Limitation: if AddInfrastructure delegated to a helper/local function the scan
//   would miss it - the contract requires direct calls from AddInfrastructure.)
// ─────────────────────────────────────────────────────────────────────────────

using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reco.Infrastructure.LibraryIntegration;
using Reco.Infrastructure.MusicalDiary;
using Reco.Infrastructure.Recommendations;
using Reco.Infrastructure.SessionHistory;
using Reco.Infrastructure.SettingsAndPrompts;

namespace Reco.Infrastructure.Tests;

public sealed class SliceHooksTests
{
    private const byte CallOpcode = 0x28;

    // Direct (non-reflective) invocations so coverage attributes the hook bodies.
    private static readonly IReadOnlyDictionary<string, Func<IServiceCollection, IConfiguration, IServiceCollection>> Hooks =
        new Dictionary<string, Func<IServiceCollection, IConfiguration, IServiceCollection>>
        {
            ["SettingsAndPrompts"] = (s, c) => s.AddSettingsAndPromptsInfrastructure(c),
            ["MusicalDiary"] = (s, c) => s.AddMusicalDiaryInfrastructure(c),
            ["Recommendations"] = (s, c) => s.AddRecommendationsInfrastructure(c),
            ["SessionHistory"] = (s, c) => s.AddSessionHistoryInfrastructure(c),
            ["LibraryIntegration"] = (s, c) => s.AddLibraryIntegrationInfrastructure(c),
            ["EnvironmentalContext"] = (s, c) => s.AddEnvironmentalContextInfrastructure(c),
        };

    // name → (declaring type full name, method name) for the signature/IL checks.
    private static readonly IReadOnlyDictionary<string, (string TypeName, string MethodName)> HookLocations =
        new Dictionary<string, (string, string)>
        {
            ["SettingsAndPrompts"] = ("Reco.Infrastructure.SettingsAndPrompts.SettingsAndPromptsServiceCollectionExtensions", "AddSettingsAndPromptsInfrastructure"),
            ["MusicalDiary"] = ("Reco.Infrastructure.MusicalDiary.MusicalDiaryServiceCollectionExtensions", "AddMusicalDiaryInfrastructure"),
            ["Recommendations"] = ("Reco.Infrastructure.Recommendations.RecommendationsServiceCollectionExtensions", "AddRecommendationsInfrastructure"),
            ["SessionHistory"] = ("Reco.Infrastructure.SessionHistory.SessionHistoryServiceCollectionExtensions", "AddSessionHistoryInfrastructure"),
            ["LibraryIntegration"] = ("Reco.Infrastructure.LibraryIntegration.LibraryIntegrationServiceCollectionExtensions", "AddLibraryIntegrationInfrastructure"),
            ["EnvironmentalContext"] = ("Reco.Infrastructure.LibraryIntegration.EnvironmentalContextServiceCollectionExtensions", "AddEnvironmentalContextInfrastructure"),
        };

    public static TheoryData<string> HookNames => new()
    {
        "SettingsAndPrompts",
        "MusicalDiary",
        "Recommendations",
        "SessionHistory",
        "LibraryIntegration",
        "EnvironmentalContext",
    };

    // Hooks still in their Phase 2 "registers nothing" state. SettingsAndPrompts (Phase 3A #41),
    // MusicalDiary (Phase 3A #42), SessionHistory (Phase 3B #50), Recommendations (Phase 3B #51) and
    // LibraryIntegration (Phase 3B #52, #53) now register their adapters; see their *ServiceCollectionExtensionsTests.cs.
    public static TheoryData<string> PlaceholderHookNames => new()
    {
        "EnvironmentalContext",
    };

    private static IConfiguration EmptyConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection().Build();

    private static MethodInfo GetHookMethod(string hookName)
    {
        var (typeName, methodName) = HookLocations[hookName];
        var type = typeof(AssemblyMarker).Assembly.GetType(typeName, throwOnError: true)!;
        return type.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
    }

    [Fact]
    public void HookTables_CoverExactlyTheSixHooks()
    {
        Hooks.Keys.Should().BeEquivalentTo(HookLocations.Keys);
        ((IEnumerable<object[]>)HookNames).Select(row => (string)row[0]).Should().BeEquivalentTo(Hooks.Keys);
        Hooks.Should().HaveCount(6);
    }

    [Theory]
    [MemberData(nameof(PlaceholderHookNames))]
    public void Hook_ReturnsSameInstance_AndRegistersNothingInPhase2(string hookName)
    {
        var services = new ServiceCollection();
        services.AddSingleton<object>(new object()); // a pre-existing registration must survive untouched
        var countBefore = services.Count;

        var result = Hooks[hookName](services, EmptyConfiguration());

        result.Should().BeSameAs(services);
        services.Count.Should().Be(countBefore);
    }

    [Fact]
    public void SettingsAndPromptsHook_ReturnsSameInstance_AndAddsItsThreeAdapters()
    {
        var services = new ServiceCollection();
        services.AddSingleton<object>(new object()); // a pre-existing registration must survive untouched
        var countBefore = services.Count;

        var result = Hooks["SettingsAndPrompts"](services, EmptyConfiguration());

        result.Should().BeSameAs(services);
        services.Count.Should().Be(countBefore + 3);
        services[0].ServiceType.Should().Be(typeof(object));
    }

    [Fact]
    public void MusicalDiaryHook_ReturnsSameInstance_AndAddsItsRepository()
    {
        var services = new ServiceCollection();
        services.AddSingleton<object>(new object()); // a pre-existing registration must survive untouched
        var countBefore = services.Count;

        var result = Hooks["MusicalDiary"](services, EmptyConfiguration());

        result.Should().BeSameAs(services);
        services.Count.Should().Be(countBefore + 1);
        services[0].ServiceType.Should().Be(typeof(object));
    }

    [Fact]
    public void SessionHistoryHook_ReturnsSameInstance_AndAddsItsRepositoryAndAssembler()
    {
        var services = new ServiceCollection();
        services.AddSingleton<object>(new object()); // a pre-existing registration must survive untouched
        var countBefore = services.Count;

        var result = Hooks["SessionHistory"](services, EmptyConfiguration());

        result.Should().BeSameAs(services);
        services.Count.Should().Be(countBefore + 2);
        services[0].ServiceType.Should().Be(typeof(object));
    }

    [Fact]
    public void RecommendationsHook_ReturnsSameInstance_AndAddsItsRepositoryAndSuggestionCache()
    {
        var services = new ServiceCollection();
        services.AddSingleton<object>(new object()); // a pre-existing registration must survive untouched
        var countBefore = services.Count;

        var result = Hooks["Recommendations"](services, EmptyConfiguration());

        result.Should().BeSameAs(services);
        services.Count.Should().Be(countBefore + 2);
        services[0].ServiceType.Should().Be(typeof(object));
    }

    [Fact]
    public void LibraryIntegrationHook_ReturnsSameInstance_AndAddsItsGatewaysCachesAndEnricher()
    {
        var services = new ServiceCollection();
        services.AddSingleton<object>(new object()); // a pre-existing registration must survive untouched

        var result = Hooks["LibraryIntegration"](services, EmptyConfiguration());

        result.Should().BeSameAs(services);
        services[0].ServiceType.Should().Be(typeof(object));
        services.Should().ContainSingle(d => d.ServiceType == typeof(Reco.Application.LibraryIntegration.Abstractions.IGeminiGateway));
        services.Should().ContainSingle(d => d.ServiceType == typeof(Reco.Application.LibraryIntegration.Abstractions.IOllamaGateway));
        services.Should().ContainSingle(d => d.ServiceType == typeof(Reco.Application.LibraryIntegration.Abstractions.ILastFmGateway));
        services.Should().ContainSingle(d => d.ServiceType == typeof(Reco.Application.LibraryIntegration.Abstractions.IClementineLibraryGateway));
        services.Should().ContainSingle(d => d.ServiceType == typeof(Reco.Application.LibraryIntegration.Abstractions.IClementineLauncherGateway));
        services.Should().ContainSingle(d => d.ServiceType == typeof(LastFmArtCache));
        services.Should().ContainSingle(d => d.ServiceType == typeof(ClementineInventoryCache));
        services.Should().ContainSingle(d => d.ServiceType == typeof(IProcessLauncher));
        services.Should().ContainSingle(d => d.ServiceType == typeof(Reco.Application.Recommendations.TrackEnricher));
    }

    [Theory]
    [MemberData(nameof(HookNames))]
    public void Hook_HasTheExactInternalStaticExtensionSignature(string hookName)
    {
        var method = GetHookMethod(hookName);

        method.Should().NotBeNull();
        method.IsStatic.Should().BeTrue();
        method.IsAssembly.Should().BeTrue("hooks are internal");
        method.ReturnType.Should().Be(typeof(IServiceCollection));
        method.IsDefined(typeof(ExtensionAttribute), inherit: false).Should().BeTrue();
        method.GetParameters().Select(p => p.ParameterType)
            .Should().Equal(typeof(IServiceCollection), typeof(IConfiguration));
        method.GetParameters().Select(p => p.Name)
            .Should().Equal("services", "configuration");

        var declaringType = method.DeclaringType!;
        declaringType.IsAbstract.Should().BeTrue();
        declaringType.IsSealed.Should().BeTrue("the declaring class is static");
        declaringType.IsPublic.Should().BeFalse("the declaring class is internal");
    }

    [Theory]
    [MemberData(nameof(HookNames))]
    public void AddInfrastructure_CallsTheHook(string hookName)
    {
        var hook = GetHookMethod(hookName);
        var addInfrastructure = typeof(DependencyInjection).GetMethod(
            nameof(DependencyInjection.AddInfrastructure),
            BindingFlags.Static | BindingFlags.Public,
            [typeof(IServiceCollection), typeof(IConfiguration)])!;
        addInfrastructure.Should().NotBeNull();

        var il = addInfrastructure.GetMethodBody()!.GetILAsByteArray()!;
        var token = BitConverter.GetBytes(hook.MetadataToken); // little-endian, as in IL

        ContainsCall(il, token).Should().BeTrue(
            $"AddInfrastructure must call {hook.DeclaringType!.Name}.{hook.Name} directly");
    }

    [Fact]
    public void AddInfrastructure_AlsoRunsEveryHookWithoutError()
    {
        var services = new ServiceCollection();

        var act = () => services.AddInfrastructure(EmptyConfiguration());

        act.Should().NotThrow();
    }

    private static bool ContainsCall(byte[] il, byte[] token)
    {
        for (var i = 0; i + 4 < il.Length; i++)
        {
            if (il[i] == CallOpcode
                && il[i + 1] == token[0]
                && il[i + 2] == token[1]
                && il[i + 3] == token[2]
                && il[i + 4] == token[3])
            {
                return true;
            }
        }
        return false;
    }
}
