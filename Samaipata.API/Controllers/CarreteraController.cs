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

/// <summary>
/// Deprecated legacy road status routes (<c>api/carretera*</c>).
/// The canonical routes live in <see cref="CarreteraV1Controller"/> under <c>api/v1/carretera</c>.
/// Every response carries <c>Deprecation: true</c> and a <c>Link</c> to its successor, and each call
/// logs one warning so remaining callers can be found before these aliases are removed.
/// </summary>
[ApiController]
[Route("api/carretera")]
public class CarreteraController : ControllerBase
{
    private readonly ISender _sender;
    private readonly IValidator<UpdateEstadoCarreteraDto> _estadoValidator;
    private readonly IValidator<UpdateCarreteraTramosDto> _tramosValidator;
    private readonly ILogger<CarreteraController> _logger;

    public CarreteraController(
        ISender sender,
        IValidator<UpdateEstadoCarreteraDto> estadoValidator,
        IValidator<UpdateCarreteraTramosDto> tramosValidator,
        ILogger<CarreteraController> logger)
    {
        _sender = sender;
        _estadoValidator = estadoValidator;
        _tramosValidator = tramosValidator;
        _logger = logger;
    }

    /// <summary>Deprecated: use <c>GET api/v1/carretera/estado</c>.</summary>
    [HttpGet]
    [AllowAnonymous]
    [Obsolete("Use GET api/v1/carretera/estado.")]
    public async Task<ActionResult<EstadoCarreteraDto>> GetEstado()
    {
        MarkDeprecated("/api/v1/carretera/estado");
        return Ok(await _sender.Send(new GetEstadoCarreteraQuery()));
    }

    /// <summary>
    /// Deprecated: use <c>PUT api/v1/carretera/estado</c>. Sets the general road status as a manual override.
    /// Requires role: SuperAdmin or JefeTransito.
    /// </summary>
    [HttpPut]
    [Authorize(Policy = "RoadAdmin")]
    [Obsolete("Use PUT api/v1/carretera/estado.")]
    public async Task<ActionResult<EstadoCarreteraDto>> UpdateEstado([FromBody] UpdateEstadoCarreteraDto dto)
    {
        MarkDeprecated("/api/v1/carretera/estado");

        var validation = await _estadoValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            return BadRequest(validation.ToValidationProblem());

        return Ok(await _sender.Send(dto.ToCommand(User)));
    }

    /// <summary>Deprecated: use <c>GET api/v1/carretera/tramos</c>.</summary>
    [HttpGet("tramos")]
    [AllowAnonymous]
    [Obsolete("Use GET api/v1/carretera/tramos.")]
    public async Task<ActionResult<EstadoCarreteraResponseDto>> GetEstadoConTramos()
    {
        MarkDeprecated("/api/v1/carretera/tramos");
        return Ok(await _sender.Send(new GetEstadoCarreteraConTramosQuery()));
    }

    /// <summary>
    /// Deprecated: use <c>PUT api/v1/carretera/tramos</c>. Updates the status of individual road sections
    /// (validated like v1). Requires role: SuperAdmin or JefeTransito.
    /// </summary>
    [HttpPut("tramos")]
    [Authorize(Policy = "RoadAdmin")]
    [Obsolete("Use PUT api/v1/carretera/tramos.")]
    public async Task<ActionResult<EstadoCarreteraResponseDto>> UpdateTramos([FromBody] UpdateCarreteraTramosDto dto)
    {
        MarkDeprecated("/api/v1/carretera/tramos");

        var validation = await _tramosValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            return BadRequest(validation.ToValidationProblem());

        return Ok(await _sender.Send(dto.ToCommand(User)));
    }

    private void MarkDeprecated(string successorPath)
    {
        Response.Headers["Deprecation"] = "true";
        Response.Headers["Link"] = $"<{successorPath}>; rel=\"successor-version\"";
        _logger.LogWarning(
            "Deprecated route {Method} {Path} called; use {Successor} instead",
            Request.Method, Request.Path.Value, successorPath);
    }
}
