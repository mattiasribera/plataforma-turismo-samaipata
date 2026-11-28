using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Policy = "SuperAdminOnly")]
public class UsuariosController : ControllerBase
{
    private readonly ISender _sender;

    public UsuariosController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UsuarioListDto>>> GetAll()
    {
        return Ok(await _sender.Send(new GetUsuariosQuery()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UsuarioListDto>> GetById(Guid id)
    {
        var usuario = await _sender.Send(new GetUsuarioByIdQuery(id));
        if (usuario == null)
            return NotFound(new ApiError { Code = "NOT_FOUND", Message = "Usuario no encontrado." });

        return Ok(usuario);
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioListDto>> Create(RegisterRequestDto dto)
    {
        var response = await _sender.Send(new CreateUsuarioCommand(dto.Email, dto.Password, dto.Nombre, dto.Rol, CurrentEmail()));
        if (response == null)
            return BadRequest(new ApiError { Code = "DUPLICATE", Message = "Ya existe un usuario con este email." });

        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateUsuarioDto dto)
    {
        var updated = await _sender.Send(new UpdateUsuarioCommand(
            id, dto.Nombre, dto.Rol, dto.EsActivo, dto.NuevaPassword, CurrentEmail()));
        if (!updated)
            return NotFound(new ApiError { Code = "NOT_FOUND", Message = "Usuario no encontrado." });

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        return await _sender.Send(new DeleteUsuarioCommand(id, CurrentEmail())) switch
        {
            DeleteUsuarioOutcome.NotFound =>
                NotFound(new ApiError { Code = "NOT_FOUND", Message = "Usuario no encontrado." }),
            DeleteUsuarioOutcome.SelfDelete =>
                BadRequest(new ApiError { Code = "SELF_DELETE", Message = "No puedes eliminarte a ti mismo." }),
            _ => NoContent(),
        };
    }

    private string? CurrentEmail() => User.FindFirst(ClaimTypes.Email)?.Value;
}
