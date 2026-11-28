using MediatR;
using Samaipata.Application.Interfaces;
using Samaipata.Application.DTOs;
using Samaipata.Core.Interfaces;

// ReSharper disable once CheckNamespace

namespace Samaipata.Application.Commands;

public record GetAllAtractivosQuery(string Language, string? Categoria = null) : IRequest<List<AtractivoResponseDto>>, ICacheableQuery<List<AtractivoResponseDto>>
{
    public string CacheKey => $"atractivos:all:{Language}:{Categoria ?? "todas"}";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);
}

public record GetAtractivosPagedQuery(
    int Page = 1,
    int PageSize = 10,
    string? SearchTerm = null,
    Guid? CategoriaId = null,
    string Language = "es"
) : IRequest<PagedResult<AtractivoResponseDto>>, ICacheableQuery<PagedResult<AtractivoResponseDto>>
{
    public string CacheKey => $"atractivos:paged:{Page}:{PageSize}:{CategoriaId?.ToString() ?? "all"}:{SearchTerm ?? ""}";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);
}

public record GetAtractivoByIdQuery(Guid Id, string Language) : IRequest<AtractivoResponseDto?>;

public record GetAtractivoBySlugQuery(string Slug, string Language) : IRequest<AtractivoResponseDto?>, ICacheableQuery<AtractivoResponseDto?>
{
    public string CacheKey => $"atractivos:slug:{Slug}:{Language}";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);
}

public record CreateAtractivoCommand(CreateAtractivoDto Dto) : IRequest<AtractivoResponseDto>;

public record UpdateAtractivoCommand(Guid Id, UpdateAtractivoDto Dto) : IRequest<AtractivoResponseDto?>;

public record DeleteAtractivoCommand(Guid Id) : IRequest<bool>;

public record GetAtractivosByCategoriaQuery(string CategoriaSlug) : IRequest<List<AtractivoResponseDto>>;

public record GetDeletedAtractivosQuery() : IRequest<List<AtractivoResponseDto>>;

public record RestoreAtractivoCommand(Guid Id) : IRequest<bool>;

public record GetResenasByAtractivoQuery(
    Guid AtractivoId,
    int Page = 1,
    int PageSize = 10
) : IRequest<PagedResult<ResenaResponseDto>>;

public record GetResenasQuery(
    int Page = 1,
    int PageSize = 20,
    string? Estado = null
) : IRequest<PagedResult<ResenaAdminDto>>;

public record UpdateResenaCommand(
    Guid Id,
    ResenaUpdateDto Dto
) : IRequest<bool>;

public record DeleteResenaCommand(Guid Id) : IRequest<bool>;

public record AddAtractivoImageCommand(
    Guid AtractivoId,
    string PublicId,
    int Orden,
    bool EsPrincipal
) : IRequest<AtractivoImagenDto?>;

public record GetAtractivoImagenQuery(Guid AtractivoId, Guid ImagenId) : IRequest<AtractivoImagenDto?>;

public record GetAtractivosRelatedQuery(Guid Id, int Take = 4, double? RadioKm = null) : IRequest<List<AtractivoResponseDto>>;