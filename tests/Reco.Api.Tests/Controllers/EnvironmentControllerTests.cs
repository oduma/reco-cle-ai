// Unit tests for GET /api/environment/context (Epic #4 Phase 3C, FR-3 / AC-6): the controller is a thin
// MediatR dispatcher that maps EnvironmentalContextResult 1:1 and always returns 200.

using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute.ExceptionExtensions;
using Reco.Api.Controllers;
using Reco.Api.DTOs;
using Reco.Application.LibraryIntegration.Models;
using Reco.Application.LibraryIntegration.Queries;

namespace Reco.Api.Tests.Controllers;

public class EnvironmentControllerTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly EnvironmentController _sut;
    private readonly CancellationToken _ct = new CancellationTokenSource().Token;

    public EnvironmentControllerTests() => _sut = new EnvironmentController(_sender);

    public static TheoryData<string?, string?, string?> Results() => new()
    {
        { "Paris, France", "The user is located in Paris, France.", "Outside it is raining, there is a light wind and as temperature is Normal" },
        { "Paris, France", "The user is located in Paris, France.", null },
        { null, null, "Outside it is a clear sky, there is no wind and as temperature is Warm" },
        { null, null, null },
    };

    [Fact]
    public async Task GetContext_SendsExactlyOneQuery_WithTheCallersToken()
    {
        _sender.Send(Arg.Any<GetEnvironmentalContextQuery>(), Arg.Any<CancellationToken>())
            .Returns(new EnvironmentalContextResult(null, null, null));

        await _sut.GetContext(_ct);

        await _sender.Received(1).Send(Arg.Any<GetEnvironmentalContextQuery>(), _ct);
        _sender.ReceivedCalls().Should().ContainSingle();
    }

    [Theory]
    [MemberData(nameof(Results))]
    public async Task GetContext_Returns200_MappingTheResultOneToOne(string? label, string? location, string? weather)
    {
        _sender.Send(Arg.Any<GetEnvironmentalContextQuery>(), _ct)
            .Returns(new EnvironmentalContextResult(label, location, weather));

        var result = await _sut.GetContext(_ct);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        ok.StatusCode.Should().Be(200);
        ok.Value.Should().Be(new EnvironmentalContextResponse(label, location, weather));
    }

    [Fact]
    public async Task GetContext_Cancellation_IsRethrown()
    {
        _sender.Send(Arg.Any<GetEnvironmentalContextQuery>(), _ct).ThrowsAsync(new OperationCanceledException());

        var act = () => _sut.GetContext(_ct);

        await act.Should().ThrowExactlyAsync<OperationCanceledException>();
    }
}
