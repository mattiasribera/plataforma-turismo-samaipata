using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/auditoria")]
[Authorize(Policy = "SuperAdminOnly")]
public class AuditoriaController : ControllerBase
{
    private readonly ISender _sender;

    public AuditoriaController(ISender sender) => _sender = sender;

    [HttpGet("actividad")]
    public async Task<ActionResult<AuditoriaResponse>> GetActividad([FromQuery] AuditoriaQueryParams query)
    {
        return Ok(await _sender.Send(new GetAuditoriaActividadQuery(
            query.UsuarioEmail, query.Accion, query.Entidad, query.Page, query.PageSize)));
    }

    [HttpGet("accesos")]
    public async Task<ActionResult<AccesosResponse>> GetAccesos([FromQuery] AccesosQueryParams query)
    {
        return Ok(await _sender.Send(new GetAuditoriaAccesosQuery(
            query.Email, query.SoloFallidos, query.SoloExitos, query.Page, query.PageSize)));
    }
}
