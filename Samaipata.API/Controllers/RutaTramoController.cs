using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;

namespace Samaipata.API.Controllers;

/// <summary>
/// RN7 road geometry (the exact drawn road), stored per segment in <c>RoadSegments</c> with an
/// append-only revision history. Writes are versioned upserts and never delete a segment.
/// </summary>
[ApiController]
[Route("api/v1/ruta-rn7")]
public class RutaTramoController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender ?? throw new ArgumentNullException(nameof(sender));

    /// <summary>Lists the segments ordered by <c>Orden</c> in the legacy RutaTramo shape.</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetTramos()
    {
        return Ok(await _sender.Send(new GetRoadSegmentsQuery()));
    }

    /// <summary>
    /// Creates or updates one segment. <c>version</c> must equal the current version (0 to create);
    /// otherwise 409. Every change appends a revision.
    /// </summary>
    [HttpPut("{zonaId}")]
    [Authorize(Policy = "RoadAdmin")]
    public async Task<IActionResult> UpsertSegment(string zonaId, [FromBody] RoadSegmentUpsertDto dto)
    {
        if (dto == null)
            return BadRequest("Body is required.");

        var result = await _sender.Send(new UpsertRoadSegmentCommand(
            zonaId, dto.Label, dto.Orden, dto.Coordenadas, dto.Version, CurrentUser()));

        return result.Outcome switch
        {
            RoadSegmentWriteOutcome.Invalid => BadRequest(result.Error),
            RoadSegmentWriteOutcome.VersionConflict =>
                Conflict(new { message = "The segment was changed by someone else.", currentVersion = result.CurrentVersion }),
            RoadSegmentWriteOutcome.SaveConflict => Conflict(new { message = "The segment was changed by someone else." }),
            _ => Ok(result.Value),
        };
    }

    /// <summary>
    /// Legacy bulk save used by the admin editor: upserts every listed segment (order = array position)
    /// in one SaveChanges. Never deletes: segments absent from the payload are left untouched.
    /// Unchanged segments keep their version and get no revision.
    /// </summary>
    [HttpPut]
    [Authorize(Policy = "RoadAdmin")]
    public async Task<IActionResult> UpdateTramos([FromBody] List<RutaTramoUpdateDto> tramos)
    {
        var items = (tramos ?? [])
            .Select(t => t == null ? null : new RoadSegmentBulkItem(t.ZonaId, t.Label, t.CoordenadasJson))
            .ToList();

        var result = await _sender.Send(new SaveRoadSegmentsCommand(items, CurrentUser()));

        return result.Outcome switch
        {
            RoadSegmentWriteOutcome.Invalid => BadRequest(result.Error),
            RoadSegmentWriteOutcome.SaveConflict => Conflict(new { message = "A segment was changed by someone else." }),
            _ => Ok(result.Value),
        };
    }

    /// <summary>Lists the revisions of one segment, newest first (no geometry).</summary>
    [HttpGet("{zonaId}/revisions")]
    [Authorize(Policy = "RoadAdmin")]
    public async Task<IActionResult> GetRevisions(string zonaId)
    {
        var revisions = await _sender.Send(new GetRoadSegmentRevisionsQuery(zonaId));
        return revisions == null ? NotFound() : Ok(revisions);
    }

    private string? CurrentUser() =>
        User?.FindFirst(ClaimTypes.Email)?.Value ?? User?.Identity?.Name;
}
