using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/itinerarios")]
public class ItinerariosController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<ItinerariosController> _logger;

    public ItinerariosController(IMediator mediator, ILogger<ItinerariosController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>Obtiene todos los itinerarios paginados (para admin).</summary>
    [Authorize(Policy = "ViewerOrAbove")]
    [HttpGet]
    public async Task<ActionResult<PagedResult<ItinerarioDto>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var result = await _mediator.Send(new GetAllItinerariosQuery(page, pageSize));
        return Ok(result);
    }

    /// <summary>Obtiene un itinerario por su ID.</summary>
    [Authorize(Policy = "ViewerOrAbove")]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ItinerarioDto>> GetById(Guid id)
    {
        var itinerario = await _mediator.Send(new GetItinerarioByIdQuery(id));
        if (itinerario == null)
            return NotFound(new { code = "NOT_FOUND", message = "Itinerario no encontrado." });

        return Ok(itinerario);
    }

    /// <summary>Crea un nuevo itinerario.</summary>
    [Authorize(Policy = "EditorOrAbove")]
    [HttpPost]
    public async Task<ActionResult<ItinerarioDto>> Create([FromBody] SaveItinerarioDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var itinerario = await _mediator.Send(new CreateItinerarioCommand(dto));
            return CreatedAtAction(nameof(GetById), new { id = itinerario.Id }, itinerario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear itinerario");
            return StatusCode(500, new { code = "INTERNAL_ERROR", message = "Error al procesar la solicitud." });
        }
    }

    /// <summary>Actualiza un itinerario existente.</summary>
    [Authorize(Policy = "EditorOrAbove")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveItinerarioDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var result = await _mediator.Send(new UpdateItinerarioCommand(id, dto));
            if (result == null)
                return NotFound(new { code = "NOT_FOUND", message = "Itinerario no encontrado." });

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar itinerario {Id}", id);
            return StatusCode(500, new { code = "INTERNAL_ERROR", message = "Error al procesar la solicitud." });
        }
    }

    /// <summary>Elimina (soft delete) un itinerario.</summary>
    [Authorize(Policy = "EditorOrAbove")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var result = await _mediator.Send(new DeleteItinerarioCommand(id));
            if (!result)
                return NotFound(new { code = "NOT_FOUND", message = "Itinerario no encontrado." });

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar itinerario {Id}", id);
            return StatusCode(500, new { code = "INTERNAL_ERROR", message = "Error al procesar la solicitud." });
        }
    }
}
