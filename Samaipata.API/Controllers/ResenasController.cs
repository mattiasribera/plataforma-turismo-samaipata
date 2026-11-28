using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;


namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/resenas")]
public class ResenasController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ResenasController> _logger;

    public ResenasController(IMediator mediator, ILogger<ResenasController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Policy = "ViewerOrAbove")]
    public async Task<ActionResult<PagedResult<ResenaAdminDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? estado = null)
    {
        try
        {
            var result = await _mediator.Send(new GetResenasQuery(page, pageSize, estado));
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener reseñas (page={Page}, estado={Estado})", page, estado);
            return StatusCode(500, new ApiError { Code = "INTERNAL_ERROR", Message = "Error al cargar las reseñas." });
        }
    }

    [HttpPatch("{id}")]
    [Authorize(Policy = "ModeradorOrAbove")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ResenaUpdateDto dto)
    {
        if (dto.EsAprobada == null)
            return BadRequest(new ApiError { Code = "BAD_REQUEST", Message = "Debe especificar esAprobada." });

        try
        {
            var result = await _mediator.Send(new UpdateResenaCommand(id, dto));
            return result ? NoContent() : NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar reseña {Id}", id);
            return StatusCode(500, new ApiError { Code = "INTERNAL_ERROR", Message = "Error al actualizar la reseña." });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "ModeradorOrAbove")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var result = await _mediator.Send(new DeleteResenaCommand(id));
            return result ? NoContent() : NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar reseña {Id}", id);
            return StatusCode(500, new ApiError { Code = "INTERNAL_ERROR", Message = "Error al eliminar la reseña." });
        }
    }
}
