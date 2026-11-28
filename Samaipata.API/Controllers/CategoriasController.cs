using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/categorias")]
public class CategoriasController : ControllerBase
{
    private readonly ISender _sender;

    public CategoriasController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoriaReadDto>>> Get()
    {
        return Ok(await _sender.Send(new GetCategoriasQuery()));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CategoriaReadDto>> GetById(Guid id)
    {
        var categoria = await _sender.Send(new GetCategoriaByIdQuery(id));
        return categoria == null ? NotFound() : Ok(categoria);
    }

    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<CategoriaReadDto>> GetBySlug(string slug)
    {
        var categoria = await _sender.Send(new GetCategoriaBySlugQuery(slug));
        return categoria == null ? NotFound() : Ok(categoria);
    }

    /// <summary>Creates a category. <c>Tipo</c> is required here (400 ValidationProblemDetails when blank).</summary>
    [Authorize(Policy = "EditorOrAbove")]
    [HttpPost]
    public async Task<ActionResult<CategoriaReadDto>> Create(CategoriaSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Tipo))
        {
            ModelState.AddModelError(nameof(CategoriaSaveDto.Tipo), CategoriaSaveDto.TipoRequiredMessage);
            return ValidationProblem(ModelState);
        }

        var response = await _sender.Send(new CreateCategoriaCommand(
            dto.Nombre, dto.Slug, dto.Tipo, dto.Icono, dto.OrdenDisplay, dto.EsActiva));
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    /// <summary>Updates a category. <c>Tipo</c> is required here too (400 ValidationProblemDetails when blank).</summary>
    [Authorize(Policy = "EditorOrAbove")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, CategoriaSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Tipo))
        {
            ModelState.AddModelError(nameof(CategoriaSaveDto.Tipo), CategoriaSaveDto.TipoRequiredMessage);
            return ValidationProblem(ModelState);
        }

        var updated = await _sender.Send(new UpdateCategoriaCommand(
            id, dto.Nombre, dto.Slug, dto.Tipo, dto.Icono, dto.OrdenDisplay, dto.EsActiva));
        return updated ? NoContent() : NotFound();
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        return await _sender.Send(new DeleteCategoriaCommand(id)) ? NoContent() : NotFound();
    }
}
