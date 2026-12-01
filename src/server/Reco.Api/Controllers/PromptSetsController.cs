using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reco.Api.DTOs;
using Reco.Application.SettingsAndPrompts.Exceptions;
using Reco.Application.SettingsAndPrompts.PromptSets;
using Reco.Domain.Common;
using Reco.Domain.SettingsAndPrompts;

namespace Reco.Api.Controllers;

/// <summary>
/// Thin MediatR dispatcher for prompt set management (Epic #2 FR-5.2). Application exceptions map
/// to <c>{ error }</c> payloads: not found → 404, name conflict → 409, invalid input → 400.
/// </summary>
[ApiController]
[Route("api/prompt-sets")]
public class PromptSetsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var sets = await sender.Send(new GetAllPromptSetsQuery(), cancellationToken);
        return Ok(sets.Select(ToDto).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreatePromptSetRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await sender.Send(
                new CreatePromptSetCommand(request.Name, request.UseSession, request.RecommendationPrompt),
                cancellationToken);
            return CreatedAtAction(nameof(GetAll), ToDto(created));
        }
        catch (PromptSetConflictException ex)
        {
            return Conflict(Error(ex));
        }
        catch (DomainException ex)
        {
            return BadRequest(Error(ex));
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdatePromptSetRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await sender.Send(
                new UpdatePromptSetCommand(id, request.Name, request.UseSession, request.RecommendationPrompt),
                cancellationToken);
            return Ok(ToDto(updated));
        }
        catch (PromptSetNotFoundException ex)
        {
            return NotFound(Error(ex));
        }
        catch (PromptSetConflictException ex)
        {
            return Conflict(Error(ex));
        }
        catch (DomainException ex)
        {
            return BadRequest(Error(ex));
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            await sender.Send(new DeletePromptSetCommand(id), cancellationToken);
            return NoContent();
        }
        catch (PromptSetNotFoundException ex)
        {
            return NotFound(Error(ex));
        }
    }

    [HttpGet("active")]
    public async Task<IActionResult> GetActive(CancellationToken cancellationToken)
    {
        var name = await sender.Send(new GetActivePromptSetNameQuery(), cancellationToken);
        return Ok(new { name });
    }

    [HttpPut("active")]
    public async Task<IActionResult> SetActive(
        [FromBody] SetActivePromptSetRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await sender.Send(new SetActivePromptSetCommand(request.Name), cancellationToken);
            return NoContent();
        }
        catch (PromptSetNotFoundException ex)
        {
            return NotFound(Error(ex));
        }
        catch (DomainException ex)
        {
            return BadRequest(Error(ex));
        }
    }

    private static object Error(Exception ex) => new { error = ex.Message };

    private static PromptSetDto ToDto(PromptSet promptSet) =>
        new(promptSet.Id, promptSet.Name.Value, promptSet.UseSession, promptSet.Template.Text);
}
