using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>
/// Activity log page (SuperAdmin). The handler clamps <c>Page</c> to at least 1 and <c>PageSize</c> to
/// 1..<see cref="MaxPageSize"/>.
/// </summary>
public record GetAuditoriaActividadQuery(string? UsuarioEmail, string? Accion, string? Entidad, int Page, int PageSize)
    : IRequest<AuditoriaResponse>
{
    /// <summary>Largest page size a caller can request.</summary>
    public const int MaxPageSize = 50;
}

/// <summary>
/// Access log page (SuperAdmin). The handler clamps <c>Page</c> to at least 1 and <c>PageSize</c> to
/// 1..<see cref="GetAuditoriaActividadQuery.MaxPageSize"/>.
/// </summary>
public record GetAuditoriaAccesosQuery(string? Email, bool? SoloFallidos, bool? SoloExitos, int Page, int PageSize)
    : IRequest<AccesosResponse>;
