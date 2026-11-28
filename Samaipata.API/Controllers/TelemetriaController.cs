using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/v1/telemetria")]
public class TelemetriaController : ControllerBase
{
    private readonly ISender _sender;

    public TelemetriaController(ISender sender) => _sender = sender;

    /// <summary>
    /// Public web interaction (WhatsApp or call click) on a servicio or atractivo. 204 when recorded, 400
    /// <c>ValidationProblemDetails</c> for invalid values, 404 when the entity does not exist or is deleted.
    /// </summary>
    [HttpPost("interaccion")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicEndpoints")]
    public async Task<IActionResult> RegistrarInteraccion([FromBody] InteraccionRequestDto dto)
    {
        var registrada = await _sender.Send(
            new RegistrarInteraccionCommand(dto.EntidadId!.Value, dto.TipoEntidad!, dto.Accion!));
        return registrada ? NoContent() : NotFound();
    }
}
