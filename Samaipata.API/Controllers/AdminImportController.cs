using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.Application.Commands;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/import")]
[Authorize(Policy = "SuperAdminOnly")]
public class AdminImportController : ControllerBase
{
    private readonly IMediator _mediator;

    public AdminImportController(IMediator mediator) => _mediator = mediator;

    [HttpGet("health")]
    public async Task<IActionResult> GetHealth()
    {
        var result = await _mediator.Send(new GetImportHealthQuery());
        return Ok(result);
    }

    [HttpPost("reset-nuclear")]
    public async Task<IActionResult> ResetNuclear()
    {
        var result = await _mediator.Send(new NuclearResetCommand());
        if (!result.Success) return BadRequest(new { Error = result.ErrorMessage, Logs = result.Logs });
        return Ok(new { Message = "Reinicio Nuclear completado.", Logs = result.Logs, Slugs = result.Slugs });
    }

    [HttpPost("setup-initial-data")]
    public async Task<IActionResult> SetupInitialData()
    {
        var result = await _mediator.Send(new SetupInitialDataCommand());
        if (!result.Success) return BadRequest(new { Error = result.ErrorMessage, Logs = result.Logs });
        return Ok(new { Message = "Setup inicial completado.", Logs = result.Logs });
    }

    [HttpPost("setup-services-initial-data")]
    public async Task<IActionResult> SetupServicesInitialData()
    {
        var result = await _mediator.Send(new SetupServicesDataCommand());
        if (!result.Success) return BadRequest(new { Error = result.ErrorMessage, Logs = result.Logs });
        return Ok(new { Message = "Setup de servicios completado.", Logs = result.Logs });
    }
}

public class AtractivoImportDto
{
    public string Nombre { get; set; } = string.Empty;
    public string CategoriaNombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? DescripcionLarga { get; set; }
    public string? ImagenUrl { get; set; }
    public int? AltitudMetros { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public int? Puntuacion { get; set; }
    public bool EsDestacado { get; set; }
    public decimal? PrecioAproximado { get; set; }
    public string? Moneda { get; set; }
    public string? Dificultad { get; set; }
    public string? MejorEpoca { get; set; }
    public int? TiempoVisitaMinutos { get; set; }
    public string? Direccion { get; set; }
    public string? UbicacionUrl { get; set; }
    public string? WhatsApp { get; set; }
    public string? HorarioApertura { get; set; } // Formato "HH:mm:ss"
    public string? HorarioCierre { get; set; }   // Formato "HH:mm:ss"
}
