// AC-11: the Phase 3B controllers are thin MediatR dispatchers. Their only constructor dependencies are
// ISender (plus their own ILogger<T>), so no legacy service or provider can leak into the HTTP layer.

using MediatR;
using Microsoft.Extensions.Logging;
using Reco.Api.Controllers;

namespace Reco.Api.Tests.Controllers;

public class ControllerDependencyTests
{
    public static TheoryData<Type, Type[]> Controllers() => new()
    {
        { typeof(RecommendationsController), [typeof(ISender), typeof(ILogger<RecommendationsController>)] },
        { typeof(SessionController), [typeof(ISender), typeof(ILogger<SessionController>)] },
        { typeof(ClementineController), [typeof(ISender)] },
        { typeof(EnvironmentController), [typeof(ISender)] },
    };

    [Theory]
    [MemberData(nameof(Controllers))]
    public void Controller_HasASingleConstructor_TakingOnlyISenderAndItsLogger(Type controller, Type[] expected)
    {
        var constructors = controller.GetConstructors();

        constructors.Should().ContainSingle();
        constructors[0].GetParameters().Select(p => p.ParameterType).Should().Equal(expected);
    }

    [Fact]
    public void ApiAssembly_HasNoLegacyServiceOrModelNamespaces()
    {
        typeof(Program).Assembly.GetTypes()
            .Select(t => t.Namespace)
            .Should().NotContain(ns => ns == "Reco.Api.Services" || ns == "Reco.Api.Models");
    }
}
