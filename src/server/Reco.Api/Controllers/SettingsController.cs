using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reco.Api.DTOs;
using Reco.Application.SettingsAndPrompts.Settings;
using Reco.Domain.Common;

namespace Reco.Api.Controllers;

/// <summary>
/// Thin MediatR dispatcher for the settings modal (Epic #2 FR-5.1). <c>GET /api/settings</c> returns
/// every stored value unmasked, secrets included (Localhost Policy A1/A2).
/// </summary>
[ApiController]
[Route("api/settings")]
public class SettingsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<SettingsResponse> GetSettings(CancellationToken cancellationToken)
    {
        var settings = await sender.Send(new GetSettingsQuery(), cancellationToken);
        return new SettingsResponse([.. settings.Select(s => new SettingsEntry(s.Key, s.Value))]);
    }

    [HttpGet("defaults")]
    public async Task<IActionResult> GetDefaults(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetSettingDefaultsQuery(), cancellationToken));

    [HttpPut]
    public async Task<IActionResult> UpdateSettings(
        [FromBody] UpdateSettingsRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await sender.Send(new UpdateSettingsCommand(request.Settings), cancellationToken);
            return NoContent();
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
