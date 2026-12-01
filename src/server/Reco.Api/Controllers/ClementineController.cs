using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reco.Api.DTOs;
using Reco.Application.LibraryIntegration.Commands;

namespace Reco.Api.Controllers;

/// <summary>
/// Thin MediatR dispatcher for <c>POST /api/clementine/add</c> (Epic #3 FR-6): 200 on success, otherwise
/// 500 with the launcher's user-safe <c>{ error }</c> reason.
/// </summary>
[ApiController]
[Route("api/clementine")]
public class ClementineController(ISender sender) : ControllerBase
{
    [HttpPost("add")]
    public async Task<IActionResult> AddToPlaylist(
        [FromBody] AddToPlaylistRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AddTracksToPlaylistCommand(request.FilePaths), cancellationToken);

        return result.IsSuccess
            ? Ok()
            : StatusCode(StatusCodes.Status500InternalServerError, new { error = result.Error });
    }
}
