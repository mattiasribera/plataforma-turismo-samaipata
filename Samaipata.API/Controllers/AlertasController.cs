using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Interfaces;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/alertas")]
public class AlertasController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AlertasController> _logger;

    public AlertasController(
        IMediator mediator,
        ILogger<AlertasController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetActivas()
    {
        return Ok(await _mediator.Send(new GetAlertasActivasQuery()));
    }

    [HttpGet("todas")]
    [Authorize(Policy = "ViewerOrAbove")]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _mediator.Send(new GetAllAlertasQuery()));
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _mediator.Send(new GetAlertaByIdQuery(id));
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "EditorOrAbove")]
    public async Task<IActionResult> Create([FromBody] AlertaCreateDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        // Si no se especifica FechaFin, expira en 7 días
        var fechaFin = dto.FechaFin ?? DateTime.UtcNow.AddDays(7);
        if (fechaFin <= DateTime.UtcNow)
            return BadRequest(new { error = "La fecha de expiración (FechaFin) debe ser futura" });

        var usuario = User.Identity?.Name ?? "sistema";

        var result = await _mediator.Send(new CreateAlertaCommand(
            dto.Titulo.Trim(), dto.Descripcion.Trim(), (int)dto.Tipo, (int)dto.Severidad,
            dto.ZonaAfectada?.Trim(), fechaFin.ToString("O"), usuario));

        if (!result.Success) return BadRequest(new { error = result.ErrorMessage });


        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpPatch("{id}/desactivar")]
    [Authorize(Policy = "EditorOrAbove")]
    public async Task<IActionResult> Desactivar(Guid id)
    {
        var result = await _mediator.Send(new DesactivarAlertaCommand(id));
        if (!result.Success) return NotFound();


        return Ok(new { mensaje = "Alerta desactivada", id });
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _mediator.Send(new DeleteAlertaCommand(id));
        if (!result.Success) return NotFound();
        return NoContent();
    }

    [HttpPost("broadcast")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> Broadcast([FromBody] BroadcastAlertaDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Mensaje))
            return BadRequest(new { error = "El mensaje es obligatorio" });

        var result = await _mediator.Send(new BroadcastAlertaCommand(dto));
        if (!result.Success) return BadRequest();

        return Ok(new { mensaje = "Alerta broadcasteada" });
    }
}
