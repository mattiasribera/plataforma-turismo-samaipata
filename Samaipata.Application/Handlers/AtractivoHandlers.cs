using Samaipata.Application.Interfaces;
using MediatR;
using AutoMapper;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

public class GetAllAtractivosHandler : IRequestHandler<GetAllAtractivosQuery, List<AtractivoResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ITranslationHelperService _translationService;

    public GetAllAtractivosHandler(IUnitOfWork unitOfWork, IMapper mapper, ITranslationHelperService translationService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _translationService = translationService;
    }

    public async Task<List<AtractivoResponseDto>> Handle(GetAllAtractivosQuery request, CancellationToken cancellationToken)
    {
        var atractivos = await _unitOfWork.Atractivos.GetAllWithIncludesAsync();

        if (!string.IsNullOrWhiteSpace(request.Categoria))
        {
            if (Guid.TryParse(request.Categoria, out var categoriaGuid))
            {
                atractivos = atractivos.Where(a => a.CategoriaId == categoriaGuid);
            }
            else
            {
                var slug = request.Categoria.Trim().ToLower();
                atractivos = atractivos.Where(a =>
                    a.Categoria != null && a.Categoria.Slug != null &&
                    a.Categoria.Slug.ToLower() == slug);
            }
        }

        var response = _mapper.Map<List<AtractivoResponseDto>>(atractivos);

        var ids = response.Select(r => r.Id).ToList();
        var translations = await _translationService.GetTranslationsBatchAsync(ids, "Atractivos", request.Language);

        foreach (var dto in response)
        {
            if (translations.TryGetValue(dto.Id, out var translation))
            {
                _translationService.ApplyTranslationObject(dto, translation);
            }
        }

        return response;
    }
}

public class GetAtractivoByIdHandler : IRequestHandler<GetAtractivoByIdQuery, AtractivoResponseDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ITranslationHelperService _translationService;

    public GetAtractivoByIdHandler(IUnitOfWork unitOfWork, IMapper mapper, ITranslationHelperService translationService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _translationService = translationService;
    }

    public async Task<AtractivoResponseDto?> Handle(GetAtractivoByIdQuery request, CancellationToken cancellationToken)
    {
        var atractivo = await _unitOfWork.Atractivos.GetByIdWithIncludesAsync(request.Id);
        if (atractivo == null) return null;

        var response = _mapper.Map<AtractivoResponseDto>(atractivo);
        await _translationService.ApplyTranslationsAsync(response, request.Id, "Atractivos", request.Language);

        return response;
    }
}

public class GetAtractivoBySlugHandler : IRequestHandler<GetAtractivoBySlugQuery, AtractivoResponseDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ITranslationHelperService _translationService;

    public GetAtractivoBySlugHandler(IUnitOfWork unitOfWork, IMapper mapper, ITranslationHelperService translationService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _translationService = translationService;
    }

    public async Task<AtractivoResponseDto?> Handle(GetAtractivoBySlugQuery request, CancellationToken cancellationToken)
    {
        var atractivo = await _unitOfWork.Atractivos.GetBySlugAsync(request.Slug);
        if (atractivo == null) return null;

        var response = _mapper.Map<AtractivoResponseDto>(atractivo);
        await _translationService.ApplyTranslationsAsync(response, atractivo.Id, "Atractivos", request.Language);

        return response;
    }
}

public class CreateAtractivoHandler : IRequestHandler<CreateAtractivoCommand, AtractivoResponseDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateAtractivoHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<AtractivoResponseDto> Handle(CreateAtractivoCommand request, CancellationToken cancellationToken)
    {
        var atractivo = _mapper.Map<Samaipata.Core.Entities.Atractivo>(request.Dto);
        
        foreach (var img in atractivo.Imagenes)
            img.AtractivoId = atractivo.Id;
        
        if (request.Dto.EtiquetaIds?.Count > 0)
        {
            foreach (var etiquetaId in request.Dto.EtiquetaIds)
            {
                atractivo.AtractivoEtiquetas.Add(new AtractivoEtiqueta
                {
                    AtractivoId = atractivo.Id,
                    EtiquetaId = etiquetaId,
                });
            }
        }
        
        await _unitOfWork.Atractivos.AddAsync(atractivo);
        await _unitOfWork.SaveChangesAsync();
        
        var created = await _unitOfWork.Atractivos.GetByIdWithIncludesAsync(atractivo.Id);
        return _mapper.Map<AtractivoResponseDto>(created);
    }
}

public class UpdateAtractivoHandler : IRequestHandler<UpdateAtractivoCommand, AtractivoResponseDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateAtractivoHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<AtractivoResponseDto?> Handle(UpdateAtractivoCommand request, CancellationToken cancellationToken)
    {
        var atractivo = await _unitOfWork.Atractivos.GetByIdWithIncludesAsync(request.Id);
        if (atractivo == null) return null;

        _mapper.Map(request.Dto, atractivo);

        if (request.Dto.Imagenes != null)
        {
            var incomingUrls = request.Dto.Imagenes
                .Where(i => i.Url != null)
                .Select(i => i.Url)
                .ToHashSet();

            foreach (var existing in atractivo.Imagenes.ToList())
            {
                if (!incomingUrls.Contains(existing.Url))
                {
                    existing.IsDeleted = true;
                    existing.DeletedAt = DateTime.UtcNow;
                }
            }

            var existingUrls = atractivo.Imagenes
                .Where(i => !i.IsDeleted)
                .Select(i => i.Url)
                .ToHashSet();

            foreach (var imgDto in request.Dto.Imagenes)
            {
                if (imgDto.Url == null) continue;

                if (!existingUrls.Contains(imgDto.Url))
                {
                    atractivo.Imagenes.Add(new AtractivoImagen
                    {
                        Id = Guid.NewGuid(),
                        AtractivoId = atractivo.Id,
                        Url = imgDto.Url,
                        PublicId = imgDto.PublicId,
                        Orden = imgDto.Orden ?? 0,
                        EsPrincipal = imgDto.EsPrincipal,
                    });
                }
                else
                {
                    var match = atractivo.Imagenes
                        .FirstOrDefault(i => i.Url == imgDto.Url && !i.IsDeleted);
                    if (match != null)
                    {
                        match.Orden = imgDto.Orden ?? match.Orden;
                        match.EsPrincipal = imgDto.EsPrincipal;
                        if (imgDto.PublicId != null)
                            match.PublicId = imgDto.PublicId;
                    }
                }
            }
        }

        if (request.Dto.EtiquetaIds != null)
        {
            var incomingTagIds = request.Dto.EtiquetaIds.ToHashSet();

            foreach (var existing in atractivo.AtractivoEtiquetas.ToList())
            {
                if (!incomingTagIds.Contains(existing.EtiquetaId))
                {
                    existing.IsDeleted = true;
                    existing.DeletedAt = DateTime.UtcNow;
                }
            }

            var existingTagIds = atractivo.AtractivoEtiquetas
                .Where(e => !e.IsDeleted)
                .Select(e => e.EtiquetaId)
                .ToHashSet();

            foreach (var etiquetaId in incomingTagIds)
            {
                if (!existingTagIds.Contains(etiquetaId))
                {
                    atractivo.AtractivoEtiquetas.Add(new AtractivoEtiqueta
                    {
                        AtractivoId = atractivo.Id,
                        EtiquetaId = etiquetaId,
                    });
                }
            }
        }

        await _unitOfWork.Atractivos.UpdateAsync(atractivo);
        await _unitOfWork.SaveChangesAsync();

        var updated = await _unitOfWork.Atractivos.GetByIdWithIncludesAsync(request.Id);
        return _mapper.Map<AtractivoResponseDto>(updated);
    }
}

public class DeleteAtractivoHandler : IRequestHandler<DeleteAtractivoCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteAtractivoHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteAtractivoCommand request, CancellationToken cancellationToken)
    {
        var atractivo = await _unitOfWork.Atractivos.GetByIdAsync(request.Id);
        if (atractivo == null) return false;

        await _unitOfWork.Atractivos.DeleteAsync(request.Id);
        await _unitOfWork.SaveChangesAsync();
        
        return true;
    }
}

public class GetAtractivosByCategoriaHandler : IRequestHandler<GetAtractivosByCategoriaQuery, List<AtractivoResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAtractivosByCategoriaHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<List<AtractivoResponseDto>> Handle(GetAtractivosByCategoriaQuery request, CancellationToken cancellationToken)
    {
        var categoria = await _unitOfWork.Categorias.GetByNombreAsync(request.CategoriaSlug);
        if (categoria == null) return new List<AtractivoResponseDto>();

        var atractivos = await _unitOfWork.Atractivos.GetByCategoriaAsync(categoria.Id);
        return _mapper.Map<List<AtractivoResponseDto>>(atractivos);
    }
}

public class GetDeletedAtractivosHandler : IRequestHandler<GetDeletedAtractivosQuery, List<AtractivoResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetDeletedAtractivosHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<List<AtractivoResponseDto>> Handle(GetDeletedAtractivosQuery request, CancellationToken cancellationToken)
    {
        var atractivos = await _unitOfWork.Atractivos.FindIgnoringFiltersAsync(a => a.IsDeleted);
        return _mapper.Map<List<AtractivoResponseDto>>(atractivos);
    }
}

public class RestoreAtractivoHandler : IRequestHandler<RestoreAtractivoCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public RestoreAtractivoHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(RestoreAtractivoCommand request, CancellationToken cancellationToken)
    {
        var atractivos = await _unitOfWork.Atractivos.FindIgnoringFiltersAsync(a => a.Id == request.Id);
        var atractivo = atractivos.FirstOrDefault();
        if (atractivo == null || !atractivo.IsDeleted) return false;

        atractivo.IsDeleted = false;
        atractivo.DeletedAt = null;
        await _unitOfWork.Atractivos.UpdateAsync(atractivo);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}

public class GetAtractivosPagedHandler : IRequestHandler<GetAtractivosPagedQuery, PagedResult<AtractivoResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ITranslationHelperService _translationService;

    public GetAtractivosPagedHandler(IUnitOfWork unitOfWork, IMapper mapper, ITranslationHelperService translationService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _translationService = translationService;
    }

    public async Task<PagedResult<AtractivoResponseDto>> Handle(GetAtractivosPagedQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 10 : Math.Min(request.PageSize, 100);

        // Pagination at DB level via SearchPagedAsync
        var (items, totalCount) = await _unitOfWork.Atractivos.SearchPagedAsync(
            request.SearchTerm ?? string.Empty, 
            request.CategoriaId,
            page,
            pageSize);

        var response = _mapper.Map<List<AtractivoResponseDto>>(items);

        // Apply translations in batch instead of N+1 queries
        var ids = response.Select(r => r.Id).ToList();
        var translations = await _translationService.GetTranslationsBatchAsync(ids, "Atractivos", request.Language);
        
        foreach (var dto in response)
        {
            if (translations.TryGetValue(dto.Id, out var translation))
            {
                _translationService.ApplyTranslationObject(dto, translation);
            }
        }

        return new PagedResult<AtractivoResponseDto>(response, totalCount, page, pageSize);
    }
}

public class GetResenasByAtractivoHandler : IRequestHandler<GetResenasByAtractivoQuery, PagedResult<ResenaResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetResenasByAtractivoHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<ResenaResponseDto>> Handle(GetResenasByAtractivoQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 10 : Math.Min(request.PageSize, 100);

        // Pagination at DB level via FindPagedAsync
        var (items, totalCount) = await _unitOfWork.Resenas.FindPagedAsync(
            r => r.AtractivoId == request.AtractivoId && r.EsAprobada,
            r => r.FechaResena,
            page,
            pageSize,
            descending: true);

        var pagedResenas = items
            .Select(r => new ResenaResponseDto
            {
                Id = r.Id,
                AtractivoId = r.AtractivoId,
                NombreAutor = r.NombreAutor,
                PaisOrigen = r.PaisOrigen,
                Puntuacion = r.Puntuacion,
                Comentario = r.Comentario,
                Idioma = r.Idioma,
                FechaResena = r.FechaResena
            })
            .ToList();

        return new PagedResult<ResenaResponseDto>(pagedResenas, totalCount, page, pageSize);
    }
}

public class GetResenasHandler : IRequestHandler<GetResenasQuery, PagedResult<ResenaAdminDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetResenasHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<ResenaAdminDto>> Handle(GetResenasQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 20 : Math.Min(request.PageSize, 100);

        // Build predicate dynamically — filter at DB level
        System.Linq.Expressions.Expression<Func<Samaipata.Core.Entities.Resena, bool>> predicate = r => !r.IsDeleted;
        if (!string.IsNullOrWhiteSpace(request.Estado))
        {
            var esAprobada = request.Estado.ToLower() == "aprobada";
            predicate = r => !r.IsDeleted && r.EsAprobada == esAprobada;
        }

        // Pagination at DB level via FindPagedAsync
        var (items, totalCount) = await _unitOfWork.Resenas.FindPagedAsync(
            predicate,
            r => r.FechaResena,
            page,
            pageSize,
            descending: true);

        // Load atractivo names only for the paged items
        var atractivoIds = items.Select(r => r.AtractivoId).Distinct().ToList();
        var atractivos = await _unitOfWork.Atractivos.FindAsync(a => atractivoIds.Contains(a.Id));
        var atractivoMap = atractivos.ToDictionary(a => a.Id, a => a.Nombre);

        var pagedResenas = items
            .Select(r => new ResenaAdminDto
            {
                Id = r.Id,
                AtractivoId = r.AtractivoId,
                NombreAtractivo = atractivoMap.GetValueOrDefault(r.AtractivoId, "Desconocido"),
                NombreAutor = r.NombreAutor,
                PaisOrigen = r.PaisOrigen,
                Puntuacion = r.Puntuacion,
                Comentario = r.Comentario,
                Idioma = r.Idioma,
                EsAprobada = r.EsAprobada,
                FechaResena = r.FechaResena
            })
            .ToList();

        return new PagedResult<ResenaAdminDto>(pagedResenas, totalCount, page, pageSize);
    }
}

public class UpdateResenaHandler : IRequestHandler<UpdateResenaCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateResenaHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(UpdateResenaCommand request, CancellationToken cancellationToken)
    {
        var resena = await _unitOfWork.Resenas.GetByIdAsync(request.Id);
        if (resena == null) return false;

        if (request.Dto.EsAprobada.HasValue)
        {
            resena.EsAprobada = request.Dto.EsAprobada.Value;
            await _unitOfWork.Resenas.UpdateAsync(resena);
            await _unitOfWork.SaveChangesAsync();
        }

        return true;
    }
}

public class DeleteResenaHandler : IRequestHandler<DeleteResenaCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteResenaHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteResenaCommand request, CancellationToken cancellationToken)
    {
        var resena = await _unitOfWork.Resenas.GetByIdAsync(request.Id);
        if (resena == null) return false;

        resena.IsDeleted = true;
        resena.DeletedAt = DateTime.UtcNow;
        await _unitOfWork.Resenas.UpdateAsync(resena);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}

public class AddAtractivoImageHandler : IRequestHandler<AddAtractivoImageCommand, AtractivoImagenDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly ICloudinaryService _cloudinaryService;

    public AddAtractivoImageHandler(IUnitOfWork uow, IMapper mapper, ICloudinaryService cloudinaryService)
    {
        _uow = uow;
        _mapper = mapper;
        _cloudinaryService = cloudinaryService;
    }

    public async Task<AtractivoImagenDto?> Handle(AddAtractivoImageCommand request, CancellationToken cancellationToken)
    {
        var url = _cloudinaryService.GetOptimizedUrl(request.PublicId, 800);
        var urlThumbnail = _cloudinaryService.GetOptimizedUrl(request.PublicId, 200, 200);

        var imagen = new AtractivoImagen
        {
            Id = Guid.NewGuid(),
            AtractivoId = request.AtractivoId,
            Url = url,
            UrlThumbnail = urlThumbnail,
            PublicId = request.PublicId,
            Orden = request.Orden,
            EsPrincipal = request.EsPrincipal
        };

        await _uow.Atractivos.AddImageAsync(request.AtractivoId, imagen, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return _mapper.Map<AtractivoImagenDto>(imagen);
    }
}

public class GetAtractivosRelatedHandler : IRequestHandler<GetAtractivosRelatedQuery, List<AtractivoResponseDto>>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public GetAtractivosRelatedHandler(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<List<AtractivoResponseDto>> Handle(GetAtractivosRelatedQuery request, CancellationToken ct)
    {
        var baseEntity = await _uow.Atractivos.GetByIdWithIncludesAsync(request.Id);
        if (baseEntity == null || baseEntity.IsDeleted)
            return new List<AtractivoResponseDto>();

        var categoriaId = baseEntity.CategoriaId;
        if (categoriaId == null) return new List<AtractivoResponseDto>();
        var allCandidates = await _uow.Atractivos.GetByCategoriaAsync(categoriaId.Value);
        var candidates = allCandidates
            .Where(a => a.Id != request.Id && a.EsActivo)
            .ToList();

        if (request.RadioKm.HasValue && baseEntity.Latitud.HasValue && baseEntity.Longitud.HasValue)
        {
            var lat0 = baseEntity.Latitud.Value;
            var lng0 = baseEntity.Longitud.Value;

            candidates = candidates
                .Where(a => a.Latitud.HasValue && a.Longitud.HasValue)
                .Select(a => new
                {
                    Entity = a,
                    Distance = Haversine(lat0, lng0, a.Latitud!.Value, a.Longitud!.Value)
                })
                .Where(x => x.Distance <= request.RadioKm.Value)
                .OrderBy(x => x.Distance)
                .Take(request.Take)
                .Select(x => x.Entity)
                .ToList();
        }
        else
        {
            candidates = candidates
                .OrderBy(_ => Guid.NewGuid())
                .Take(request.Take)
                .ToList();
        }

        return _mapper.Map<List<AtractivoResponseDto>>(candidates);
    }

    private static double Haversine(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRad(double deg) => deg * Math.PI / 180;
}