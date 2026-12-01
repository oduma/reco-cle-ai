using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reco.Api.DTOs;
using Reco.Application.MusicalDiary;
using Reco.Application.MusicalDiary.Exceptions;
using Reco.Domain.Common;

namespace Reco.Api.Controllers;

/// <summary>
/// Thin MediatR dispatcher for the Musical Diary (Epic #2 FR-5.3). Invalid dates map to 400 and days
/// without user prompts to 422, both as <c>{ error }</c>. Logs never include prompt contents.
/// </summary>
[ApiController]
[Route("api/diary")]
public class DiaryController(ISender sender, ILogger<DiaryController> logger) : ControllerBase
{
    [HttpGet("active-dates")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetActiveDates(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetActiveDiaryDatesQuery(), cancellationToken));

    [HttpPost("entry")]
    public async Task<ActionResult<DiaryEntryResponse>> GetOrGenerateEntry(
        [FromBody] DiaryEntryRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var entry = await sender.Send(
                new GetOrGenerateDiaryEntryCommand(request.Date, request.Force, request.Provider),
                cancellationToken);
            return Ok(new DiaryEntryResponse(entry.Content, entry.IsFromCache, entry.GeneratedAt));
        }
        catch (DomainException ex)
        {
            logger.LogWarning("[Diary] Bad request: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (DiaryNoActivityException ex)
        {
            logger.LogWarning("[Diary] No data: {Message}", ex.Message);
            return UnprocessableEntity(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            // Legacy provider adapters signal an empty/unusable diary reply this way; keep the
            // pre-Phase-3A contract (422 with the provider's message) instead of a bare 500.
            logger.LogWarning("[Diary] Generation failed: {Message}", ex.Message);
            return UnprocessableEntity(new { error = ex.Message });
        }
    }
}
