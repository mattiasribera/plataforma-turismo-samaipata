using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.API.Services;
using Samaipata.Application.Commands;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/v1/incidentes")]
[Tags("Incidentes")]
[Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("PublicEndpoints")]
public class IncidentesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<IncidentesController> _logger;

    public IncidentesController(
        IMediator mediator,
        ILogger<IncidentesController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<IncidenteResponseDto>>> GetIncidentes()
    {
        var result = await _mediator.Send(new GetIncidentesQuery());
        return Ok(result.Select(MapToDto));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<IncidenteResponseDto>> GetIncidente(int id)
    {
        var result = await _mediator.Send(new GetIncidenteByIdQuery(id));
        if (result == null) return NotFound(new { error = "Incidente no encontrado" });
        return Ok(MapToDto(result));
    }

    [HttpPost]
    [Authorize(Policy = "RoadAdmin")]
    public async Task<ActionResult<IncidenteResponseDto>> CreateIncidente([FromBody] CreateIncidenteDto dto)
    {
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? "unknown";

        var result = await _mediator.Send(new CreateIncidenteCommand(new CreateIncidenteData
        {
            Ruta = dto.Ruta, Tramo = dto.Tramo, Zona = dto.Zona,
            Latitud = dto.Latitud, Longitud = dto.Longitud,
            Sector = dto.Sector, ProgInicio = dto.ProgInicio,
            NivelAlerta = dto.NivelAlerta, Estado = dto.Estado,
            Evento = dto.Evento, Clima = dto.Clima,
            HorarioCorte = dto.HorarioCorte, Desvio = dto.Desvio,
            Descripcion = dto.Descripcion, FotoUrl = dto.FotoUrl,
            FechaIncidente = dto.FechaIncidente
        }, email));

        if (!result.Success) return BadRequest(new { error = result.ErrorMessage });

        _logger.LogInformation("📍 INCIDENTE CREADO [{Email}]: {Zona} - Nivel {Nivel}", email, dto.Zona, dto.NivelAlerta);


        return CreatedAtAction(nameof(GetIncidente), new { id = result.Data!.Id }, MapToDto(result.Data));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "RoadAdmin")]
    public async Task<ActionResult<IncidenteResponseDto>> UpdateIncidente(int id, [FromBody] UpdateIncidenteDto dto)
    {
        var result = await _mediator.Send(new UpdateIncidenteCommand(id, new UpdateIncidenteData
        {
            Ruta = dto.Ruta, Tramo = dto.Tramo, Zona = dto.Zona,
            Latitud = dto.Latitud, Longitud = dto.Longitud,
            Sector = dto.Sector, ProgInicio = dto.ProgInicio,
            NivelAlerta = dto.NivelAlerta, Estado = dto.Estado,
            Evento = dto.Evento, Clima = dto.Clima,
            HorarioCorte = dto.HorarioCorte, Desvio = dto.Desvio,
            Descripcion = dto.Descripcion, FotoUrl = dto.FotoUrl,
            FechaIncidente = dto.FechaIncidente
        }));

        if (!result.Success)
        {
            if (result.ErrorMessage == "Incidente no encontrado") return NotFound(new { error = result.ErrorMessage });
            return BadRequest(new { error = result.ErrorMessage });
        }

        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        _logger.LogInformation("✏️ INCIDENTE ACTUALIZADO [{Email}]: ID {Id} - {Zona}", email, id, dto.Zona);


        return Ok(MapToDto(result.Data!));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "RoadAdmin")]
    public async Task<IActionResult> DeleteIncidente(int id)
    {
        var result = await _mediator.Send(new DeleteIncidenteCommand(id));

        if (!result.Success)
        {
            if (result.ErrorMessage == "Incidente no encontrado") return NotFound(new { error = result.ErrorMessage });
            return BadRequest(new { error = result.ErrorMessage });
        }

        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        _logger.LogInformation("🗑️ INCIDENTE ELIMINADO [{Email}]: ID {Id}", email, id);


        return Ok(new { message = "Incidente eliminado", id = result.DeletedId });
    }

    private static IncidenteResponseDto MapToDto(IncidenteDto src) => new()
    {
        Id = src.Id, Ruta = src.Ruta, Tramo = src.Tramo, Zona = src.Zona,
        Latitud = src.Latitud, Longitud = src.Longitud,
        UbicacionLng = (double?)src.Longitud, UbicacionLat = (double?)src.Latitud,
        Sector = src.Sector, ProgInicio = src.ProgInicio,
        NivelAlerta = src.NivelAlerta, Estado = src.Estado,
        Evento = src.Evento, Clima = src.Clima,
        HorarioCorte = src.HorarioCorte, Desvio = src.Desvio,
        Descripcion = src.Descripcion, FotoUrl = src.FotoUrl,
        FechaIncidente = src.FechaIncidente,
        FechaActualizacion = src.FechaActualizacion,
        Fuente = src.Fuente, IsManual = src.IsManual,
        CreadoPor = src.CreadoPor
    };
}
