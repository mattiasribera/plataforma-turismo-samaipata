using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/ubicaciones")]
public class UbicacionesController : ControllerBase
{
    private readonly ISender _sender;

    public UbicacionesController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UbicacionReadDto>>> Get()
    {
        return Ok(await _sender.Send(new GetUbicacionesQuery()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UbicacionReadDto>> GetById(Guid id)
    {
        var ubicacion = await _sender.Send(new GetUbicacionByIdQuery(id));
        if (ubicacion == null)
            return NotFound(new ApiError { Code = "NOT_FOUND", Message = "Ubicación no encontrada" });

        return Ok(ubicacion);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPost]
    public async Task<ActionResult<UbicacionReadDto>> Create(UbicacionSaveDto dto)
    {
        var response = await _sender.Send(new CreateUbicacionCommand(
            dto.Nombre, dto.Slug, dto.Latitud, dto.Longitud, dto.Direccion));
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [Authorize(Policy = "EditorOrAbove")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UbicacionSaveDto dto)
    {
        var updated = await _sender.Send(new UpdateUbicacionCommand(
            id, dto.Nombre, dto.Slug, dto.Latitud, dto.Longitud, dto.Direccion));
        if (!updated)
            return NotFound(new ApiError { Code = "NOT_FOUND", Message = "Ubicación no encontrada" });

        return NoContent();
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _sender.Send(new DeleteUbicacionCommand(id));
        return result.Outcome switch
        {
            DeleteUbicacionOutcome.NotFound =>
                NotFound(new ApiError { Code = "NOT_FOUND", Message = "Ubicación no encontrada" }),
            DeleteUbicacionOutcome.HasDependencies => BadRequest(new ApiError
            {
                Code = "DEPENDENCIES_EXIST",
                Message = $"No se puede eliminar. Hay {result.AtractivosCount} atractivo(s) y {result.ServiciosCount} servicio(s) asociados a esta ubicación."
            }),
            _ => NoContent(),
        };
    }

    [Authorize(Policy = "SuperAdminOnly")]
    [HttpPost("{id:guid}/mover")]
    public async Task<IActionResult> MoverDependencias(Guid id, [FromBody] MoverUbicacionRequest request)
    {
        var result = await _sender.Send(new MoverUbicacionDependenciasCommand(id, request.UbicacionDestinoId));
        return result.Outcome switch
        {
            MoverUbicacionOutcome.OrigenNotFound =>
                NotFound(new ApiError { Code = "NOT_FOUND", Message = "Ubicación de origen no encontrada" }),
            MoverUbicacionOutcome.DestinoNotFound =>
                NotFound(new ApiError { Code = "NOT_FOUND", Message = "Ubicación de destino no encontrada" }),
            _ => Ok(new
            {
                Message = "Dependencias movidas exitosamente",
                AtractivosMovidos = result.AtractivosMovidos,
                ServiciosMovidos = result.ServiciosMovidos
            }),
        };
    }
}

public class MoverUbicacionRequest
{
    public Guid UbicacionDestinoId { get; set; }
}
