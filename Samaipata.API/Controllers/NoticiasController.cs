using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
public class NoticiasController : ControllerBase
{
    private readonly IMediator _mediator;

    public NoticiasController(IMediator mediator) => _mediator = mediator;

    [ResponseCache(Duration = 300)]
    [AllowAnonymous]
    [HttpGet("api/v1/noticias")]
    public async Task<ActionResult<PagedResult<NoticiaResumenDto>>> GetPublicas(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 12)
    {
        var result = await _mediator.Send(new GetNoticiasPublicasQuery(page, pageSize));
        return Ok(result);
    }
    [ResponseCache(Duration = 300)]

    [AllowAnonymous]
    [HttpGet("api/v1/noticias/{slug}")]
    public async Task<ActionResult<NoticiaDto>> GetPublicaBySlug(string slug)
    {
        var result = await _mediator.Send(new GetNoticiaBySlugQuery(slug));
        if (result == null) return NotFound();
        return Ok(result);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpGet("api/admin/noticias")]
    public async Task<ActionResult<PagedResult<NoticiaResumenDto>>> GetAll(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? estado = null)
    {
        var result = await _mediator.Send(new GetNoticiasPagedQuery(page, pageSize, estado));
        return Ok(result);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpGet("api/admin/noticias/{id}")]
    public async Task<ActionResult<NoticiaDto>> GetById(Guid id)
    {
        var result = await _mediator.Send(new GetNoticiaByIdQuery(id));
        if (result == null) return NotFound();
        return Ok(result);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPost("api/admin/noticias")]
    public async Task<ActionResult<NoticiaDto>> Create([FromBody] AddNoticiaDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ContenidoHtml))
            return BadRequest(new { error = "El contenido es obligatorio" });

        var result = await _mediator.Send(new CreateNoticiaCommand(
            dto.Titulo, dto.Slug, dto.Resumen, dto.ContenidoHtml,
            dto.FechaEvento, dto.Estado ?? "Borrador",
            dto.ImagenPrincipalPublicId, dto.ImagenPrincipalUrl));

        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPut("api/admin/noticias/{id}")]
    public async Task<ActionResult<NoticiaDto>> Update(Guid id, [FromBody] AddNoticiaDto dto)
    {
        var result = await _mediator.Send(new UpdateNoticiaCommand(
            id, dto.Titulo, dto.Slug, dto.Resumen, dto.ContenidoHtml,
            dto.FechaEvento, dto.Estado,
            dto.ImagenPrincipalPublicId, dto.ImagenPrincipalUrl));

        if (result == null) return NotFound();
        return Ok(result);
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpDelete("api/admin/noticias/{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _mediator.Send(new DeleteNoticiaCommand(id));
        if (!result) return NotFound();
        return NoContent();
    }
}
