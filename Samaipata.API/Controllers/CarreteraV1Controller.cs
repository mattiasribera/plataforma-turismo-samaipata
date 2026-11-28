using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.API.Mapping;
using Samaipata.API.Validators;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/v1/carretera")]
[Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("PublicEndpoints")]
public class CarreteraV1Controller : ControllerBase
{
    private readonly ISender _sender;
    private readonly IValidator<UpdateEstadoCarreteraDto> _estadoValidator;
    private readonly IValidator<UpdateCarreteraTramosDto> _tramosValidator;

    public CarreteraV1Controller(
        ISender sender,
        IValidator<UpdateEstadoCarreteraDto> estadoValidator,
        IValidator<UpdateCarreteraTramosDto> tramosValidator)
    {
        _sender = sender;
        _estadoValidator = estadoValidator;
        _tramosValidator = tramosValidator;
    }

    [HttpGet("estado")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EstadoCarreteraResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<EstadoCarreteraResponseDto>> GetEstado()
    {
        return Ok(await _sender.Send(new GetEstadoCarreteraConTramosQuery()));
    }

    /// <summary>
    /// Sets the general road status as a manual override. Validated: <c>NivelAlerta</c> must be 1-3.
    /// When <c>TramosJson</c> is omitted the stored per-section status is kept.
    /// Requires role: SuperAdmin or JefeTransito.
    /// </summary>
    [HttpPut("estado")]
    [Authorize(Policy = "RoadAdmin")]
    [ProducesResponseType(typeof(EstadoCarreteraDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EstadoCarreteraDto>> UpdateEstado([FromBody] UpdateEstadoCarreteraDto dto)
    {
        var validation = await _estadoValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            return BadRequest(validation.ToValidationProblem());

        return Ok(await _sender.Send(dto.ToCommand(User)));
    }

    /// <summary>Road status with the per-section detail (same payload as <c>GET estado</c>).</summary>
    [HttpGet("tramos")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EstadoCarreteraResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<EstadoCarreteraResponseDto>> GetTramos()
    {
        return Ok(await _sender.Send(new GetEstadoCarreteraConTramosQuery()));
    }

    /// <summary>
    /// Updates the status of individual road sections. Validated: at least one section, each
    /// <c>NivelAlerta</c> 1-3. Requires role: SuperAdmin or JefeTransito.
    /// </summary>
    [HttpPut("tramos")]
    [Authorize(Policy = "RoadAdmin")]
    [ProducesResponseType(typeof(EstadoCarreteraResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EstadoCarreteraResponseDto>> UpdateTramos([FromBody] UpdateCarreteraTramosDto dto)
    {
        var validation = await _tramosValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            return BadRequest(validation.ToValidationProblem());

        return Ok(await _sender.Send(dto.ToCommand(User)));
    }

    [HttpGet("puntos")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<PuntoReferenciaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PuntoReferenciaDto>>> GetPuntos()
    {
        return Ok(await _sender.Send(new GetPuntosReferenciaQuery()));
    }

    [HttpGet("summary")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CarreteraSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CarreteraSummaryDto>> GetSummary()
    {
        return Ok(await _sender.Send(new GetCarreteraSummaryQuery()));
    }

    [HttpGet("incidentes")]
    [AllowAnonymous]
    [Produces("application/geo+json", "application/json")]
    [ProducesResponseType(typeof(GeoJsonFeatureCollection), StatusCodes.Status200OK)]
    public async Task<ActionResult<GeoJsonFeatureCollection>> GetIncidentes(
        [FromQuery] int? nivelMin = null,
        [FromQuery] string? ruta = null)
    {
        var result = await _sender.Send(new GetIncidentesGeoJsonQuery(nivelMin, ruta));
        return Ok(result);
    }

    [HttpGet("abc/estado")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAbcEstado()
    {
        var data = await _sender.Send(new GetAbcEstadoQuery());
        if (data == null)
            return StatusCode(503, new { error = "Servicio ABC no disponible" });
        return Ok(data);
    }

    [HttpGet("abc/geojson")]
    [AllowAnonymous]
    [Produces("application/geo+json")]
    public async Task<ActionResult> GetAbcGeoJson()
    {
        var data = await _sender.Send(new GetAbcGeoJsonQuery());
        if (data == null)
            return StatusCode(503, new { error = "Servicio ABC no disponible" });
        return Ok(data);
    }

    /// <summary>
    /// Real state of the background ABC sync (in memory; unknown until the first attempt after startup).
    /// Requires role: SuperAdmin or JefeTransito.
    /// </summary>
    [HttpGet("abc/sync-status")]
    [Authorize(Policy = "RoadAdmin")]
    [ProducesResponseType(typeof(AbcSyncStatusDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AbcSyncStatusDto>> GetAbcSyncStatus()
    {
        return Ok(await _sender.Send(new GetAbcSyncStatusQuery()));
    }
}
