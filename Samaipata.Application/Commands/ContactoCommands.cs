using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>
/// Lists contact form submissions (PII) for the admin panel. Out-of-range paging values are clamped by the
/// handler: <c>Page</c> to at least 1 and <c>PageSize</c> to 1..<see cref="MaxPageSize"/>.
/// </summary>
public record GetContactosQuery(int Page = 1, int PageSize = 20, string? Search = null)
    : IRequest<ContactosPagedResponseDto>
{
    /// <summary>Largest page size a caller can request.</summary>
    public const int MaxPageSize = 100;
}

/// <summary>Stores a public contact form submission. Values are trimmed and blank optionals become null.</summary>
public record CreateContactoCommand(string? Nombre, string Email, string? Telefono, string? Mensaje)
    : IRequest<ContactoListItemDto>;

/// <summary>Soft-deletes a contact. Returns <c>false</c> when it does not exist (or is already deleted).</summary>
public record DeleteContactoCommand(Guid Id) : IRequest<bool>;
