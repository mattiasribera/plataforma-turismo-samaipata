using MediatR;
using Samaipata.Application.Interfaces;
using Samaipata.Application.DTOs;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Commands;

public record CreateNoticiaCommand(
    string Titulo,
    string? Slug,
    string? Resumen,
    string ContenidoHtml,
    DateTime? FechaEvento,
    string Estado,
    string? ImagenPrincipalPublicId,
    string? ImagenPrincipalUrl
) : IRequest<NoticiaDto>;

public record UpdateNoticiaCommand(
    Guid Id,
    string? Titulo,
    string? Slug,
    string? Resumen,
    string? ContenidoHtml,
    DateTime? FechaEvento,
    string? Estado,
    string? ImagenPrincipalPublicId,
    string? ImagenPrincipalUrl
) : IRequest<NoticiaDto?>;

public record DeleteNoticiaCommand(Guid Id) : IRequest<bool>;

public record GetNoticiaByIdQuery(Guid Id) : IRequest<NoticiaDto?>;

public record GetNoticiaBySlugQuery(string Slug) : IRequest<NoticiaDto?>;

public record GetNoticiasPagedQuery(
    int Page = 1,
    int PageSize = 20,
    string? Estado = null
) : IRequest<PagedResult<NoticiaResumenDto>>;

public record GetNoticiasPublicasQuery(
    int Page = 1,
    int PageSize = 12
) : IRequest<PagedResult<NoticiaResumenDto>>, ICacheableQuery<PagedResult<NoticiaResumenDto>>
{
    public string CacheKey => $"noticias:publicas:{Page}:{PageSize}";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(2);
}
