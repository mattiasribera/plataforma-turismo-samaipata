using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/contactos")]
public class ContactosController : ControllerBase
{
    private readonly ISender _sender;

    public ContactosController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Lists contact form submissions (PII) for the admin panel. Paginated and searchable.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = "EditorOrAbove")]
    public async Task<ActionResult<ContactosPagedResponseDto>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null)
    {
        return await _sender.Send(new GetContactosQuery(page, pageSize, search));
    }

    /// <summary>
    /// Public contact form submission. Only the create DTO fields are bound.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting("PublicEndpoints")]
    public async Task<ActionResult<ContactoListItemDto>> Create([FromBody] ContactoCreateDto dto)
    {
        var result = await _sender.Send(new CreateContactoCommand(dto.Nombre, dto.Email, dto.Telefono, dto.Mensaje));
        return CreatedAtAction(nameof(GetAll), null, result);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "EditorOrAbove")]
    public async Task<IActionResult> Delete(Guid id)
    {
        return await _sender.Send(new DeleteContactoCommand(id)) ? NoContent() : NotFound();
    }
}
