using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.API.DTOs;
using Samaipata.API.Services;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/atractivos")]
[Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("PublicEndpoints")]
public class AtractivosController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AtractivosController> _logger;
    private readonly IAuditService _auditService;

    public AtractivosController(IMediator mediator, ILogger<AtractivosController> logger, IAuditService auditService)
    {
        _mediator = mediator;
        _logger = logger;
        _auditService = auditService;
    }

    private string GetRequestedLanguage()
    {
        return HttpContext.Items["RequestedLanguage"] as string ?? "es";
    }

    [ResponseCache(Duration = 300)]
    [HttpGet]
    public async Task<ActionResult<PagedResult<AtractivoResponseDto>>> Get([FromQuery] AtractivoQueryParametersDto parameters)
    {
        var language = GetRequestedLanguage();
        var atractivos = await _mediator.Send(new GetAllAtractivosQuery(language, parameters.Categoria));
        
        return Ok(new PagedResult<AtractivoResponseDto>(atractivos, atractivos.Count, parameters.Page, parameters.PageSize));
    }

    [ResponseCache(Duration = 300)]
    [HttpGet("{id}")]
    public async Task<ActionResult<AtractivoResponseDto>> GetById(Guid id)
    {
        var language = GetRequestedLanguage();
        var atractivo = await _mediator.Send(new GetAtractivoByIdQuery(id, language));
        
        if (atractivo == null) return NotFound();
        return Ok(atractivo);
    }

    [ResponseCache(Duration = 300)]
    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<AtractivoResponseDto>> GetBySlug(string slug)
    {
        var language = GetRequestedLanguage();
        var atractivo = await _mediator.Send(new GetAtractivoBySlugQuery(slug, language));
        
        if (atractivo == null) 
            return NotFound(new ApiError { Code = "NOT_FOUND", Message = $"Slug '{slug}' no encontrado." });
        
        return Ok(atractivo);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPost]
    public async Task<ActionResult<AtractivoResponseDto>> Create([FromBody] CreateAtractivoDto dto)
    {
        try 
        {
            var response = await _mediator.Send(new CreateAtractivoCommand(dto));
            await _auditService.LogAsync("Creó", "Atractivo", response.Id, null, dto);
            return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiError { Code = "BAD_REQUEST", Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear atractivo");
            return StatusCode(500, new ApiError { Code = "INTERNAL_ERROR", Message = "Error al procesar la solicitud" });
        }
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAtractivoDto dto)
    {
        try 
        {
            var existente = await _mediator.Send(new GetAtractivoByIdQuery(id, "es"));
            var response = await _mediator.Send(new UpdateAtractivoCommand(id, dto));
            if (response == null) return NotFound();
            
            await _auditService.LogAsync("Actualizó", "Atractivo", id, existente, dto);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiError { Code = "BAD_REQUEST", Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar atractivo {Id}", id);
            return StatusCode(500, new ApiError { Code = "INTERNAL_ERROR", Message = "Error al procesar la solicitud" });
        }
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try 
        {
            var existente = await _mediator.Send(new GetAtractivoByIdQuery(id, "es"));
            var result = await _mediator.Send(new DeleteAtractivoCommand(id));
            if (!result) return NotFound();
            
            await _auditService.LogAsync("Eliminó", "Atractivo", id, existente, null);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar atractivo {Id}", id);
            return StatusCode(500, new ApiError { Code = "INTERNAL_ERROR", Message = "Error al procesar la solicitud" });
        }
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpGet("deleted")]
    public async Task<ActionResult<IEnumerable<AtractivoResponseDto>>> GetDeleted()
    {
        var atractivos = await _mediator.Send(new GetDeletedAtractivosQuery());
        return Ok(atractivos);
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpPut("{id}/restore")]
    public async Task<IActionResult> Restore(Guid id)
    {
        var result = await _mediator.Send(new RestoreAtractivoCommand(id));
        if (!result)
            return NotFound(new ApiError { Code = "NOT_FOUND", Message = "Atractivo eliminado no encontrado." });
        
        await _auditService.LogAsync("Restauró", "Atractivo", id, null, null);
        return NoContent();
    }

    [ResponseCache(Duration = 300)]
    [HttpGet("categoria/{categoriaSlug}")]
    public async Task<ActionResult<IEnumerable<AtractivoResponseDto>>> GetByCategoria(string categoriaSlug)
    {
        var atractivos = await _mediator.Send(new GetAtractivosByCategoriaQuery(categoriaSlug));
        return Ok(atractivos);
    }

    [ResponseCache(Duration = 300)]
    [HttpGet("paged")]
    public async Task<ActionResult<PagedResult<AtractivoResponseDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? searchTerm = null,
        [FromQuery] Guid? categoriaId = null)
    {
        var language = GetRequestedLanguage();
        var result = await _mediator.Send(new GetAtractivosPagedQuery(page, pageSize, searchTerm, categoriaId, language));
        return Ok(result);
    }

    [ResponseCache(Duration = 300)]
    [HttpGet("{id}/relacionados")]
    public async Task<ActionResult<IEnumerable<AtractivoResponseDto>>> GetRelated(
        Guid id,
        [FromQuery] int take = 4,
        [FromQuery] double? radioKm = null)
    {
        var result = await _mediator.Send(new GetAtractivosRelatedQuery(id, take, radioKm));
        return Ok(result);
    }

    [ResponseCache(Duration = 300)]
    [HttpGet("{id}/resenas")]
    public async Task<ActionResult<PagedResult<ResenaResponseDto>>> GetResenas(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _mediator.Send(new GetResenasByAtractivoQuery(id, page, pageSize));
        return Ok(result);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPost("{id}/imagenes")]
    public async Task<ActionResult<AtractivoImagenDto>> AddImage(Guid id, [FromBody] AddImagenDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.PublicId))
            return BadRequest(new { error = "PublicId es obligatorio" });

        var result = await _mediator.Send(new AddAtractivoImageCommand(
            id, dto.PublicId, dto.Orden, dto.EsPrincipal));

        if (result == null)
            return NotFound(new { error = "Atractivo no encontrado" });

        return CreatedAtAction(nameof(GetById), new { id }, result);
    }
}