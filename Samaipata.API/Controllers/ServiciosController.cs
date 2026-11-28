using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Net.Http.Headers;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

/// <summary>
/// Servicios. The list and GET by id hide inactive servicios from public reads (anonymous or below Editor);
/// EditorOrAbove callers (the admin app, same routes with its JWT cookie or bearer token) also see them, and
/// those responses are sent <c>private, no-store</c> so no cache keeps them. Both routes vary by
/// <c>Authorization</c> and <c>Cookie</c>, so a cached public response is not reused for a signed-in caller.
/// GET by slug and relacionados always read active servicios only. Deleted servicios are never read here.
/// </summary>
[ApiController]
[Route("api/servicios")]
public class ServiciosController : ControllerBase
{
    private const string AdminReadPolicy = "EditorOrAbove";
    private const string CredentialHeaders = "Authorization,Cookie";

    private readonly ISender _sender;
    private readonly IAuthorizationService _authorization;

    public ServiciosController(ISender sender, IAuthorizationService authorization)
    {
        _sender = sender;
        _authorization = authorization;
    }

    [ResponseCache(Duration = 300, VaryByHeader = CredentialHeaders)]
    [HttpGet]
    public async Task<ActionResult<PagedResult<ServicioReadDto>>> Get([FromQuery] ServicioQueryParameters parameters)
    {
        return Ok(await _sender.Send(new GetServiciosQuery(
            parameters.Page, parameters.PageSize, parameters.SortBy, parameters.IsDescending,
            parameters.Search, parameters.Destacados, parameters.Categoria, parameters.Subcategoria,
            await IncludeInactiveForCallerAsync())));
    }

    [ResponseCache(Duration = 300)]
    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<ServicioReadDto>> GetBySlug(string slug)
    {
        var servicio = await _sender.Send(new GetServicioBySlugQuery(slug));
        if (servicio == null) return NotFound(new ApiError { Code = "NOT_FOUND", Message = $"Servicio '{slug}' no encontrado." });
        return Ok(servicio);
    }

    [ResponseCache(Duration = 300)]
    [HttpGet("{id}/relacionados")]
    public async Task<ActionResult<IEnumerable<ServicioReadDto>>> GetRelated(
        Guid id,
        [FromQuery] int take = 4,
        [FromQuery] double? radioKm = null)
    {
        return Ok(await _sender.Send(new GetServiciosRelacionadosQuery(id, take, radioKm)));
    }

    [ResponseCache(Duration = 300, VaryByHeader = CredentialHeaders)]
    [HttpGet("{id}")]
    public async Task<ActionResult<ServicioReadDto>> GetById(Guid id)
    {
        var servicio = await _sender.Send(new GetServicioByIdQuery(id, await IncludeInactiveForCallerAsync()));
        if (servicio == null) return NotFound();
        return Ok(servicio);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPost]
    public async Task<ActionResult<ServicioReadDto>> Create(ServicioSaveDto dto)
    {
        try
        {
            var id = await _sender.Send(ToWriteFields(dto, new CreateServicioCommand()));
            // Inactive servicios are hidden from GET by id, but the 201 still carries the created servicio.
            var readDto = await _sender.Send(new GetServicioByIdQuery(id, IncludeInactive: true));
            return CreatedAtAction(nameof(GetById), new { id }, readDto);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiError { Code = "BAD_REQUEST", Message = ex.Message });
        }
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, ServicioSaveDto dto)
    {
        try
        {
            var result = await _sender.Send(ToWriteFields(dto, new UpdateServicioCommand(id)));
            if (!result) return NotFound();
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiError { Code = "BAD_REQUEST", Message = ex.Message });
        }
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _sender.Send(new DeleteServicioCommand(id));
        if (!result) return NotFound();
        return NoContent();
    }

    // The route id is ignored: the action lists every soft-deleted servicio (kept as before).
    [Authorize(Policy = "SuperAdminOnly")]
    [HttpGet("{id}/deleted")]
    public async Task<ActionResult<IEnumerable<ServicioReadDto>>> GetDeleted()
    {
        return Ok(await _sender.Send(new GetServiciosEliminadosQuery()));
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpPut("{id}/restore")]
    public async Task<IActionResult> Restore(Guid id)
    {
        var result = await _sender.Send(new RestoreServicioCommand(id));
        if (!result) return NotFound(new ApiError { Code = "NOT_FOUND", Message = "Servicio eliminado no encontrado." });
        return NoContent();
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPut("{id}/imagenes/reordenar")]
    public async Task<IActionResult> ReorderImages(Guid id, [FromBody] List<ActualizarOrdenImagenDto> orden)
    {
        var result = await _sender.Send(new ReorderServicioImagenesCommand(
            id, orden.Select(o => new ServicioImagenOrden(o.Id, o.Orden)).ToList()));
        if (!result) return NotFound();
        return NoContent();
    }

    /// <summary>
    /// True for EditorOrAbove callers, whose response is then marked <c>private, no-store</c> (overriding the
    /// public <see cref="ResponseCacheAttribute"/> header, which is set before the action runs).
    /// </summary>
    private async Task<bool> IncludeInactiveForCallerAsync()
    {
        var includeInactive = User.Identity?.IsAuthenticated == true
            && (await _authorization.AuthorizeAsync(User, AdminReadPolicy)).Succeeded;
        if (includeInactive)
            Response.Headers.CacheControl = $"{CacheControlHeaderValue.NoStoreString}, {CacheControlHeaderValue.PrivateString}";
        return includeInactive;
    }

    private static T ToWriteFields<T>(ServicioSaveDto dto, T command) where T : ServicioWriteFields => command with
    {
        Nombre = dto.Nombre,
        Slug = dto.Slug,
        Descripcion = dto.Descripcion,
        Subcategoria = dto.Subcategoria,
        Imagenes = dto.Imagenes?.Select(i => new ServicioImagenInput(i.Id, i.Url, i.PublicId, i.Orden, i.EsPrincipal)).ToList(),
        PrecioDesde = dto.PrecioDesde,
        PrecioHasta = dto.PrecioHasta,
        HorarioAtencion = dto.HorarioAtencion,
        EsActivo = dto.EsActivo,
        EsDestacado = dto.EsDestacado,
        WhatsApp = dto.WhatsApp,
        Telefono = dto.Telefono,
        Direccion = dto.Direccion,
        Latitud = dto.Latitud,
        Longitud = dto.Longitud,
        UbicacionId = dto.UbicacionId,
        CategoriaId = dto.CategoriaId,
    };
}
