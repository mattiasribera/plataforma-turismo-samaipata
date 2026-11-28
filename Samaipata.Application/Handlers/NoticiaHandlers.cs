using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

public static class NoticiaMapping
{
    public static NoticiaDto ToDto(Noticia n) => new()
    {
        Id = n.Id, Titulo = n.Titulo, Slug = n.Slug, Resumen = n.Resumen,
        ContenidoHtml = n.ContenidoHtml, FechaEvento = n.FechaEvento,
        Estado = n.Estado.ToString(),
        ImagenPrincipalPublicId = n.ImagenPrincipalPublicId,
        ImagenPrincipalUrl = n.ImagenPrincipalUrl,
        CreatedAt = n.CreatedAt, UpdatedAt = n.UpdatedAt,
    };

    public static NoticiaResumenDto ToResumen(Noticia n) => new()
    {
        Id = n.Id, Titulo = n.Titulo, Slug = n.Slug, Resumen = n.Resumen,
        FechaEvento = n.FechaEvento, Estado = n.Estado.ToString(),
        ImagenPrincipalUrl = n.ImagenPrincipalUrl,
        CreatedAt = n.CreatedAt, UpdatedAt = n.UpdatedAt,
    };
}

public static class SlugHelper
{
    public static string Slugify(string text)
    {
        var slug = text.ToLowerInvariant();
        slug = System.Text.RegularExpressions.Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = System.Text.RegularExpressions.Regex.Replace(slug, @"\s+", "-");
        slug = System.Text.RegularExpressions.Regex.Replace(slug, @"-+", "-");
        return slug.Trim('-');
    }
}

public class CreateNoticiaHandler : IRequestHandler<CreateNoticiaCommand, NoticiaDto>
{
    private readonly IUnitOfWork _uow;

    public CreateNoticiaHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<NoticiaDto> Handle(CreateNoticiaCommand request, CancellationToken ct)
    {
        var slug = request.Slug?.Trim() ?? SlugHelper.Slugify(request.Titulo);

        if (await _uow.Noticias.AnyBySlugAsync(slug))
        {
            var baseSlug = slug;
            var counter = 1;
            while (await _uow.Noticias.AnyBySlugAsync(slug))
                slug = $"{baseSlug}-{counter++}";
        }

        var noticia = new Noticia
        {
            Titulo = request.Titulo.Trim(),
            Slug = slug,
            Resumen = request.Resumen?.Trim(),
            ContenidoHtml = request.ContenidoHtml,
            FechaEvento = request.FechaEvento,
            Estado = Enum.TryParse<EstadoNoticia>(request.Estado, true, out var estado) ? estado : EstadoNoticia.Borrador,
            ImagenPrincipalPublicId = request.ImagenPrincipalPublicId?.Trim(),
            ImagenPrincipalUrl = request.ImagenPrincipalUrl?.Trim(),
        };

        await _uow.Noticias.AddAsync(noticia);
        await _uow.SaveChangesAsync(ct);

        return NoticiaMapping.ToDto(noticia);
    }
}

public class UpdateNoticiaHandler : IRequestHandler<UpdateNoticiaCommand, NoticiaDto?>
{
    private readonly IUnitOfWork _uow;

    public UpdateNoticiaHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<NoticiaDto?> Handle(UpdateNoticiaCommand request, CancellationToken ct)
    {
        var noticia = await _uow.Noticias.GetByIdAsync(request.Id);
        if (noticia == null) return null;

        if (request.Titulo != null) noticia.Titulo = request.Titulo.Trim();
        if (request.Slug != null) noticia.Slug = request.Slug.Trim();
        if (request.Resumen != null) noticia.Resumen = request.Resumen.Trim();
        if (request.ContenidoHtml != null) noticia.ContenidoHtml = request.ContenidoHtml;
        if (request.FechaEvento != null) noticia.FechaEvento = request.FechaEvento;
        if (request.Estado != null && Enum.TryParse<EstadoNoticia>(request.Estado, true, out var estado))
            noticia.Estado = estado;
        if (request.ImagenPrincipalPublicId != null) noticia.ImagenPrincipalPublicId = request.ImagenPrincipalPublicId.Trim();
        if (request.ImagenPrincipalUrl != null) noticia.ImagenPrincipalUrl = request.ImagenPrincipalUrl.Trim();

        await _uow.SaveChangesAsync(ct);
        return NoticiaMapping.ToDto(noticia);
    }
}

public class DeleteNoticiaHandler : IRequestHandler<DeleteNoticiaCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public DeleteNoticiaHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(DeleteNoticiaCommand request, CancellationToken ct)
    {
        var noticia = await _uow.Noticias.GetByIdAsync(request.Id);
        if (noticia == null) return false;

        noticia.IsDeleted = true;
        noticia.DeletedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

public class GetNoticiaByIdHandler : IRequestHandler<GetNoticiaByIdQuery, NoticiaDto?>
{
    private readonly IUnitOfWork _uow;

    public GetNoticiaByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<NoticiaDto?> Handle(GetNoticiaByIdQuery request, CancellationToken ct)
    {
        var n = await _uow.Noticias.GetByIdAsync(request.Id);
        return n == null ? null : NoticiaMapping.ToDto(n);
    }
}

public class GetNoticiaBySlugHandler : IRequestHandler<GetNoticiaBySlugQuery, NoticiaDto?>
{
    private readonly IUnitOfWork _uow;

    public GetNoticiaBySlugHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<NoticiaDto?> Handle(GetNoticiaBySlugQuery request, CancellationToken ct)
    {
        var n = await _uow.Noticias.GetBySlugAsync(request.Slug);
        return n == null ? null : NoticiaMapping.ToDto(n);
    }
}

public class GetNoticiasPagedHandler : IRequestHandler<GetNoticiasPagedQuery, PagedResult<NoticiaResumenDto>>
{
    private readonly IUnitOfWork _uow;

    public GetNoticiasPagedHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResult<NoticiaResumenDto>> Handle(GetNoticiasPagedQuery request, CancellationToken ct)
    {
        EstadoNoticia? estado = null;
        if (!string.IsNullOrWhiteSpace(request.Estado)
            && Enum.TryParse<EstadoNoticia>(request.Estado, true, out var parsed))
            estado = parsed;

        var (items, totalCount) = await _uow.Noticias.GetPagedAsync(estado, request.Page, request.PageSize);

        return new PagedResult<NoticiaResumenDto>
        {
            Items = items.Select(NoticiaMapping.ToResumen).ToList(),
            Metadata = new PagedMetadata
            {
                TotalCount = totalCount, PageSize = request.PageSize, CurrentPage = request.Page,
                TotalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize),
            }
        };
    }
}

public class GetNoticiasPublicasHandler : IRequestHandler<GetNoticiasPublicasQuery, PagedResult<NoticiaResumenDto>>
{
    private readonly IUnitOfWork _uow;

    public GetNoticiasPublicasHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResult<NoticiaResumenDto>> Handle(GetNoticiasPublicasQuery request, CancellationToken ct)
    {
        var (items, totalCount) = await _uow.Noticias.GetPublicasPagedAsync(request.Page, request.PageSize);

        return new PagedResult<NoticiaResumenDto>
        {
            Items = items.Select(NoticiaMapping.ToResumen).ToList(),
            Metadata = new PagedMetadata
            {
                TotalCount = totalCount, PageSize = request.PageSize, CurrentPage = request.Page,
                TotalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize),
            }
        };
    }
}
