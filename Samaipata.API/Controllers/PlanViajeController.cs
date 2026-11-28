using Microsoft.AspNetCore.Authorization;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/plan-viaje")]
[AllowAnonymous]
public class PlanViajeController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<PlanViajeController> _logger;

    public PlanViajeController(IMediator mediator, ILogger<PlanViajeController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene el plan de viaje por DeviceToken.
    /// Endpoint anónimo — el portal web usa device-token, no JWT.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PlanViajeDto>> GetByToken([FromQuery] string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return BadRequest(new { code = "BAD_REQUEST", message = "El token es obligatorio." });

        var plan = await _mediator.Send(new GetPlanViajeQuery(token));
        if (plan == null)
            return NotFound(new { code = "NOT_FOUND", message = "Plan de viaje no encontrado." });

        return Ok(plan);
    }

    /// <summary>
    /// Crea o actualiza (upsert) un plan de viaje completo.
    /// Endpoint anónimo — el portal web usa device-token, no JWT.
    /// </summary>
    [HttpPut]
    public async Task<ActionResult<PlanViajeDto>> Save([FromBody] SavePlanViajeDto dto)
    {
        try
        {
            var plan = await _mediator.Send(new SavePlanViajeCommand(dto));
            return Ok(plan);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar plan de viaje para token {DeviceToken}", dto.DeviceToken);
            return StatusCode(500, new { code = "INTERNAL_ERROR", message = "Error al procesar la solicitud." });
        }
    }

    /// <summary>
    /// Elimina (soft delete) un plan de viaje por DeviceToken.
    /// Endpoint anónimo — el portal web usa device-token, no JWT.
    /// </summary>
    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return BadRequest(new { code = "BAD_REQUEST", message = "El token es obligatorio." });

        try
        {
            var result = await _mediator.Send(new DeletePlanViajeCommand(token));
            if (!result)
                return NotFound(new { code = "NOT_FOUND", message = "Plan de viaje no encontrado." });

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar plan de viaje con token {DeviceToken}", token);
            return StatusCode(500, new { code = "INTERNAL_ERROR", message = "Error al procesar la solicitud." });
        }
    }
}
