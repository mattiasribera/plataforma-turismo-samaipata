using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/buscar")]
public class SearchController : ControllerBase
{
    private readonly ISender _sender;

    public SearchController(ISender sender) => _sender = sender;

    [HttpGet]
    public async Task<ActionResult<List<SearchResultDto>>> Get(
        [FromQuery] string q,
        [FromQuery] int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest(new { message = "El parámetro 'q' es obligatorio." });

        q = q.Trim();
        if (q.Length > 200)
            return BadRequest(new { message = "El parámetro 'q' no puede exceder 200 caracteres." });

        if (limit < 1) limit = 1;
        if (limit > 50) limit = 50;

        var results = await _sender.Send(new SearchQuery(q, limit));
        return Ok(results);
    }

    /// <summary>
    /// A finished public search (result selected, Enter, or a zero-result search left alone), reported by the web.
    /// The search itself records nothing because the web searches as the visitor types. 204 when recorded, 400
    /// <c>ValidationProblemDetails</c> for invalid values.
    /// </summary>
    [HttpPost("log")]
    [AllowAnonymous]
    [EnableRateLimiting("PublicEndpoints")]
    public async Task<IActionResult> Log([FromBody] RegistrarBusquedaRequestDto dto)
    {
        await _sender.Send(new RegistrarBusquedaCommand(dto.Termino!, dto.ResultadosCount!.Value));
        return NoContent();
    }

    [HttpGet("stats")]
    [Authorize(Policy = "EditorOrAbove")]
    public async Task<IActionResult> GetStats([FromQuery] int limit = 10)
    {
        var stats = await _sender.Send(new GetSearchStatsQuery(limit));
        return Ok(stats);
    }
}
