using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

/// <summary>
/// Useful data entries. Inactive entries are hidden from public reads (anonymous or below Editor): excluded from
/// the list and 404 by id. EditorOrAbove callers (the admin app, same routes with its JWT) also see inactive ones.
/// Categorias and emergencias always list active entries only.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DatosUtilesController : ControllerBase
{
    private const string AdminReadPolicy = "EditorOrAbove";

    private readonly ISender _sender;
    private readonly IAuthorizationService _authorization;

    public DatosUtilesController(ISender sender, IAuthorizationService authorization)
    {
        _sender = sender;
        _authorization = authorization;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<DatoUtilReadDto>>> Get([FromQuery] DatoUtilQueryParameters parameters)
    {
        return Ok(await _sender.Send(new GetDatosUtilesQuery(
            parameters.Page, parameters.PageSize, parameters.SortBy, parameters.IsDescending,
            parameters.Search, parameters.Categoria, await CanSeeInactiveAsync())));
    }

    [HttpGet("categorias")]
    public async Task<ActionResult<IEnumerable<string>>> GetCategorias()
    {
        return Ok(await _sender.Send(new GetDatoUtilCategoriasQuery()));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<DatoUtilReadDto>> GetById(Guid id)
    {
        var dato = await _sender.Send(new GetDatoUtilByIdQuery(id, await CanSeeInactiveAsync()));
        if (dato == null) return NotFound();
        return Ok(dato);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPost]
    public async Task<ActionResult<DatoUtilReadDto>> Create(DatoUtilSaveDto dto)
    {
        var result = await _sender.Send(new CreateDatoUtilCommand(ToFields(dto)));
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, DatoUtilSaveDto dto)
    {
        var result = await _sender.Send(new UpdateDatoUtilCommand(id, ToFields(dto)));
        if (!result) return BadRequest(new { Message = "Error al actualizar el dato útil. Verifique el ID." });
        return NoContent();
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _sender.Send(new DeleteDatoUtilCommand(id));
        if (!result) return NotFound();
        return NoContent();
    }

    [HttpGet("emergencias")]
    public async Task<ActionResult> GetEmergencias()
    {
        return Ok(await _sender.Send(new GetContactosEmergenciaQuery()));
    }

    private async Task<bool> CanSeeInactiveAsync() =>
        User.Identity?.IsAuthenticated == true
        && (await _authorization.AuthorizeAsync(User, AdminReadPolicy)).Succeeded;

    private static DatoUtilFields ToFields(DatoUtilSaveDto dto) => new(
        dto.Categoria, dto.Titulo, dto.Descripcion, dto.Valor, dto.Icono, dto.Telefono,
        dto.Latitud, dto.Longitud, dto.OrdenDisplay, dto.EsActivo, dto.EsEmergencia);
}
