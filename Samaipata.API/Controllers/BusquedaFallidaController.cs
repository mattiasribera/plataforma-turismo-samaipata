using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/busquedas-fallidas")]
[Authorize(Policy = "ViewerOrAbove")]
public class BusquedaFallidaController : ControllerBase
{
    private readonly ISender _sender;

    public BusquedaFallidaController(ISender sender) => _sender = sender;

    [HttpGet]
    public async Task<ActionResult<PagedResult<BusquedaFallidaDto>>> Get(
        [FromQuery] bool? atendidas = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return Ok(await _sender.Send(new GetBusquedasFallidasQuery(atendidas, search, page, pageSize)));
    }

    [HttpGet("top")]
    public async Task<ActionResult<IEnumerable<BusquedaFallidaResumenDto>>> GetTop(
        [FromQuery] int cantidad = 10)
    {
        return Ok(await _sender.Send(new GetTopBusquedasFallidasQuery(cantidad)));
    }

    /// <summary>Marks a failed search as handled. Requires EditorOrAbove (the reads stay ViewerOrAbove).</summary>
    [Authorize(Policy = "EditorOrAbove")]
    [HttpPut("{id}/atender")]
    public async Task<IActionResult> MarcarAtendida(Guid id, [FromBody] string? notasAdmin = null)
    {
        var result = await _sender.Send(new MarcarBusquedaFallidaAtendidaCommand(id, notasAdmin));
        if (!result) return NotFound();
        return NoContent();
    }
}
