using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reco.Api.DTOs;
using Reco.Application.LibraryIntegration.Queries;

namespace Reco.Api.Controllers;

/// <summary>
/// Thin MediatR dispatcher for <c>GET /api/environment/context</c> (Epic #4 FR-3). Always returns 200;
/// when the provider lookups fail the degraded body has all members <see langword="null"/>.
/// </summary>
[ApiController]
[Route("api/environment")]
public class EnvironmentController(ISender sender) : ControllerBase
{
    [HttpGet("context")]
    public async Task<ActionResult<EnvironmentalContextResponse>> GetContext(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetEnvironmentalContextQuery(), cancellationToken);

        return Ok(new EnvironmentalContextResponse(result.LocationLabel, result.LocationContext, result.WeatherContext));
    }
}
