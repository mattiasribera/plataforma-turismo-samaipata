using MediatR;
using Microsoft.Extensions.Logging;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>Entity to DTO mapping and shared rules of the Servicios vertical.</summary>
public static class ServicioMapping
{
    /// <summary>Most servicios that may be destacado at the same time.</summary>
    public const int MaxDestacados = 4;

    public const string DestacadosLimitMessage = "Límite de 4 servicios destacados alcanzado.";

    /// <summary>Servicios that count towards <see cref="MaxDestacados"/>: active, not deleted destacados.</summary>
    public static readonly System.Linq.Expressions.Expression<Func<Servicio, bool>> CountsAsDestacado =
        s => s.EsDestacado && s.EsActivo && s.DeletedAt == null;

    /// <summary>Read model of the Servicios endpoints, with display fallbacks for missing values.</summary>
    public static ServicioReadDto ToReadDto(Servicio s) => new()
    {
        Id = s.Id,
        Nombre = s.Nombre,
        Slug = s.Slug,
        Descripcion = s.Descripcion ?? string.Empty,
        Subcategoria = s.Subcategoria,
        UbicacionId = s.UbicacionId,
        CategoriaId = s.CategoriaId,
        Imagenes = s.Imagenes?.OrderBy(i => i.Orden).Select(i => new ImagenReadDto
        {
            Id = i.Id,
            Url = i.Url,
            PublicId = i.PublicId,
            Orden = i.Orden,
            EsPrincipal = i.EsPrincipal
        }).ToList() ?? new List<ImagenReadDto>(),
        Ubicacion = s.Ubicacion == null ? null : new UbicacionSlimDto
        {
            Id = s.Ubicacion.Id,
            Nombre = s.Ubicacion.Nombre,
            Latitud = s.Ubicacion.Latitud,
            Longitud = s.Ubicacion.Longitud,
            Direccion = s.Ubicacion.Direccion
        },
        Categoria = s.Categoria == null ? null : new CategoriaSlimDto
        {
            Id = s.Categoria.Id,
            Nombre = s.Categoria.Nombre,
            Slug = s.Categoria.Slug
        },
        PrecioDesde = s.PrecioDesde ?? 0,
        PrecioHasta = s.PrecioHasta ?? 0,
        HorarioAtencion = s.HorarioAtencion ?? "Consultar",
        EsActivo = s.EsActivo,
        EsDestacado = s.EsDestacado,
        Direccion = s.Direccion ?? s.Ubicacion?.Direccion ?? "Samaipata, Bolivia",
        WhatsApp = s.WhatsApp ?? string.Empty,
        Telefono = s.Telefono ?? string.Empty,
        Latitud = s.Latitud ?? s.Ubicacion?.Latitud ?? -18.1790,
        Longitud = s.Longitud ?? s.Ubicacion?.Longitud ?? -63.8760
    };

    /// <summary>Builds a new image row. The id is always server-generated: a client id may belong to another
    /// servicio or to a soft-deleted row and would collide on the primary key.</summary>
    internal static ServicioImagen ToImagen(ServicioImagenInput img) => new()
    {
        Id = Guid.NewGuid(),
        Url = img.Url,
        PublicId = img.PublicId,
        Orden = img.Orden,
        EsPrincipal = img.EsPrincipal
    };

    /// <summary>Coordinates come from the linked ubicacion when it exists, otherwise from the request.</summary>
    internal static async Task<(double? Latitud, double? Longitud)> ResolveCoordinatesAsync(IUnitOfWork uow, ServicioWriteFields fields)
    {
        double? latitud = fields.Latitud;
        double? longitud = fields.Longitud;

        if (fields.UbicacionId.HasValue && fields.UbicacionId != Guid.Empty)
        {
            var ubicacion = await uow.Ubicaciones.GetByIdAsync(fields.UbicacionId.Value);
            if (ubicacion != null)
            {
                latitud = ubicacion.Latitud;
                longitud = ubicacion.Longitud;
            }
        }

        return (latitud, longitud);
    }

    /// <summary>Deletes images from Cloudinary; failures are logged and ignored.</summary>
    internal static async Task DeleteFromCloudinaryAsync(ICloudinaryService cloudinary, ILogger logger, IEnumerable<ServicioImagen> imagenes)
    {
        foreach (var img in imagenes)
        {
            if (!string.IsNullOrEmpty(img.PublicId))
            {
                try { await cloudinary.DeleteImageAsync(img.PublicId); }
                catch (Exception ex) { logger.LogWarning(ex, "No se pudo eliminar imagen {PublicId} de Cloudinary", img.PublicId); }
            }
        }
    }
}

public class GetServiciosHandler : IRequestHandler<GetServiciosQuery, PagedResult<ServicioReadDto>>
{
    private readonly IUnitOfWork _uow;

    public GetServiciosHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResult<ServicioReadDto>> Handle(GetServiciosQuery request, CancellationToken ct)
    {
        // The API binding model caps PageSize at 50; a page below 1 is treated as the first page.
        var page = Math.Max(1, request.Page);
        var (servicios, totalCount) = await _uow.Servicios.GetActivePagedAsync(new ServicioListCriteria(
            page, request.PageSize, request.SortBy, request.IsDescending,
            request.Search, request.Destacados, request.Categoria, request.Subcategoria, request.IncludeInactive));

        var dtos = servicios.Select(ServicioMapping.ToReadDto);
        return new PagedResult<ServicioReadDto>(dtos, totalCount, page, request.PageSize);
    }
}

public class GetServicioBySlugHandler : IRequestHandler<GetServicioBySlugQuery, ServicioReadDto?>
{
    private readonly IUnitOfWork _uow;

    public GetServicioBySlugHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ServicioReadDto?> Handle(GetServicioBySlugQuery request, CancellationToken ct)
    {
        var s = await _uow.Servicios.GetActiveBySlugWithDetailsAsync(request.Slug);
        return s != null ? ServicioMapping.ToReadDto(s) : null;
    }
}

public class GetServicioByIdHandler : IRequestHandler<GetServicioByIdQuery, ServicioReadDto?>
{
    private readonly IUnitOfWork _uow;

    public GetServicioByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<ServicioReadDto?> Handle(GetServicioByIdQuery request, CancellationToken ct)
    {
        var s = await _uow.Servicios.GetActiveByIdWithDetailsAsync(request.Id, request.IncludeInactive);
        return s != null ? ServicioMapping.ToReadDto(s) : null;
    }
}

public class GetServiciosRelacionadosHandler : IRequestHandler<GetServiciosRelacionadosQuery, List<ServicioReadDto>>
{
    private readonly IUnitOfWork _uow;

    public GetServiciosRelacionadosHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<ServicioReadDto>> Handle(GetServiciosRelacionadosQuery request, CancellationToken ct)
    {
        // Same visibility as GET by id: an inactive or deleted base has no related servicios.
        var baseEntity = await _uow.Servicios.GetActiveByIdWithDetailsAsync(request.Id);
        if (baseEntity == null) return new List<ServicioReadDto>();

        var candidates = await _uow.Servicios.GetRelatedCandidatesAsync(request.Id, baseEntity.CategoriaId);

        if (request.RadioKm.HasValue && baseEntity.Latitud.HasValue && baseEntity.Longitud.HasValue)
        {
            var lat0 = baseEntity.Latitud.Value;
            var lng0 = baseEntity.Longitud.Value;

            candidates = candidates
                .Where(s => s.Latitud.HasValue && s.Longitud.HasValue)
                .Select(s => new
                {
                    Entity = s,
                    Distance = Haversine(lat0, lng0, s.Latitud!.Value, s.Longitud!.Value)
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

        return candidates.Select(ServicioMapping.ToReadDto).ToList();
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

public class GetServiciosEliminadosHandler : IRequestHandler<GetServiciosEliminadosQuery, List<ServicioReadDto>>
{
    private readonly IUnitOfWork _uow;

    public GetServiciosEliminadosHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<List<ServicioReadDto>> Handle(GetServiciosEliminadosQuery request, CancellationToken ct)
    {
        var servicios = await _uow.Servicios.GetSoftDeletedWithDetailsAsync();
        return servicios.Select(ServicioMapping.ToReadDto).ToList();
    }
}

public class CreateServicioHandler : IRequestHandler<CreateServicioCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly IHtmlSanitizer _htmlSanitizer;

    public CreateServicioHandler(IUnitOfWork uow, IHtmlSanitizer htmlSanitizer)
    {
        _uow = uow;
        _htmlSanitizer = htmlSanitizer;
    }

    public async Task<Guid> Handle(CreateServicioCommand request, CancellationToken ct)
    {
        // Only active destacados count, so an inactive one is never over the limit.
        if (request.EsDestacado && request.EsActivo)
        {
            var totalDestacados = await _uow.Servicios.CountAsync(ServicioMapping.CountsAsDestacado);
            if (totalDestacados >= ServicioMapping.MaxDestacados)
            {
                throw new InvalidOperationException(ServicioMapping.DestacadosLimitMessage);
            }
        }

        var (latitud, longitud) = await ServicioMapping.ResolveCoordinatesAsync(_uow, request);

        var servicio = new Servicio
        {
            Id = Guid.NewGuid(),
            Nombre = request.Nombre,
            Slug = request.Slug,
            Descripcion = _htmlSanitizer.Sanitize(request.Descripcion ?? string.Empty),
            Subcategoria = request.Subcategoria,
            PrecioDesde = request.PrecioDesde,
            PrecioHasta = request.PrecioHasta,
            HorarioAtencion = request.HorarioAtencion,
            EsActivo = request.EsActivo,
            EsDestacado = request.EsDestacado,
            Direccion = request.Direccion,
            WhatsApp = request.WhatsApp,
            Telefono = request.Telefono,
            Latitud = latitud,
            Longitud = longitud,
            UbicacionId = request.UbicacionId,
            CategoriaId = request.CategoriaId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        if (servicio.UbicacionId == null || servicio.UbicacionId == Guid.Empty)
        {
            var nuevaUbicacionId = Guid.NewGuid();
            await _uow.Ubicaciones.AddAsync(new Ubicacion
            {
                Id = nuevaUbicacionId,
                Nombre = $"Ubicación de {servicio.Nombre}",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            servicio.UbicacionId = nuevaUbicacionId;
        }

        if (request.Imagenes != null && request.Imagenes.Any())
        {
            foreach (var img in request.Imagenes)
            {
                servicio.Imagenes.Add(ServicioMapping.ToImagen(img));
            }
        }

        await _uow.Servicios.AddAsync(servicio);
        await _uow.SaveChangesAsync(ct);
        return servicio.Id;
    }
}

public class UpdateServicioHandler : IRequestHandler<UpdateServicioCommand, bool>
{
    private readonly IUnitOfWork _uow;
    private readonly IHtmlSanitizer _htmlSanitizer;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly ILogger<UpdateServicioHandler> _logger;

    public UpdateServicioHandler(
        IUnitOfWork uow,
        IHtmlSanitizer htmlSanitizer,
        ICloudinaryService cloudinaryService,
        ILogger<UpdateServicioHandler> logger)
    {
        _uow = uow;
        _htmlSanitizer = htmlSanitizer;
        _cloudinaryService = cloudinaryService;
        _logger = logger;
    }

    public async Task<bool> Handle(UpdateServicioCommand request, CancellationToken ct)
    {
        var id = request.Id;
        var servicio = await _uow.Servicios.GetByIdAsync(id);
        if (servicio == null) return false;

        // The limit applies when the servicio becomes an active destacado (turning destacado on or reactivating one).
        var wasCounted = servicio.EsDestacado && servicio.EsActivo && servicio.DeletedAt == null;
        if (request.EsDestacado && request.EsActivo && !wasCounted)
        {
            var totalDestacados = await _uow.Servicios.CountAsync(s =>
                s.EsDestacado && s.EsActivo && s.DeletedAt == null && s.Id != id);
            if (totalDestacados >= ServicioMapping.MaxDestacados)
            {
                throw new InvalidOperationException(ServicioMapping.DestacadosLimitMessage);
            }
        }

        var (latitud, longitud) = await ServicioMapping.ResolveCoordinatesAsync(_uow, request);

        // Sent images that are current images are kept; current images not sent are removed. Removed images and
        // the replaced asset of a kept image are deleted from Cloudinary before the rows change.
        var enviadas = request.Imagenes ?? [];
        var actuales = (await _uow.Servicios.GetImagenesForUpdateAsync(id)).ToDictionary(i => i.Id);
        var enviadasPorId = enviadas.Where(i => actuales.ContainsKey(i.Id))
            .GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.Last());
        var removidas = actuales.Values.Where(i => !enviadasPorId.ContainsKey(i.Id)).ToList();
        var assetsReemplazados = actuales.Values
            .Where(i => enviadasPorId.TryGetValue(i.Id, out var enviada) && i.PublicId != enviada.PublicId);
        await ServicioMapping.DeleteFromCloudinaryAsync(_cloudinaryService, _logger, removidas.Concat(assetsReemplazados).ToList());
        if (removidas.Any()) _uow.Servicios.RemoveImagenes(removidas);

        servicio.Nombre = request.Nombre;
        servicio.Slug = request.Slug;
        servicio.Descripcion = _htmlSanitizer.Sanitize(request.Descripcion ?? string.Empty);
        servicio.Subcategoria = request.Subcategoria;
        servicio.PrecioDesde = request.PrecioDesde;
        servicio.PrecioHasta = request.PrecioHasta;
        servicio.HorarioAtencion = request.HorarioAtencion;
        servicio.EsActivo = request.EsActivo;
        servicio.CategoriaId = request.CategoriaId;
        servicio.UbicacionId = request.UbicacionId;
        servicio.EsDestacado = request.EsDestacado;
        servicio.Direccion = request.Direccion;
        servicio.WhatsApp = request.WhatsApp;
        servicio.Telefono = request.Telefono;
        servicio.Latitud = latitud;
        servicio.Longitud = longitud;
        servicio.UpdatedAt = DateTime.UtcNow;

        foreach (var img in enviadas)
        {
            if (actuales.TryGetValue(img.Id, out var actual))
            {
                actual.Url = img.Url;
                actual.PublicId = img.PublicId;
                actual.Orden = img.Orden;
                actual.EsPrincipal = img.EsPrincipal;
                continue;
            }

            var imagen = ServicioMapping.ToImagen(img);
            imagen.ServicioId = id;
            _uow.Servicios.AddImagen(imagen);
        }

        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

public class DeleteServicioHandler : IRequestHandler<DeleteServicioCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public DeleteServicioHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(DeleteServicioCommand request, CancellationToken ct)
    {
        // The images are loaded (tracked) so the DbContext soft-delete cascade reaches them.
        // Their Cloudinary assets are kept: a restore brings the rows back pointing at them.
        var servicio = await _uow.Servicios.GetWithImagenesForUpdateAsync(request.Id);
        if (servicio == null) return false;

        await _uow.Servicios.DeleteAsync(servicio.Id);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

public class RestoreServicioHandler : IRequestHandler<RestoreServicioCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public RestoreServicioHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(RestoreServicioCommand request, CancellationToken ct)
    {
        var servicio = await _uow.Servicios.GetSoftDeletedForUpdateAsync(request.Id);
        if (servicio == null) return false;

        // The delete cascade stamps the images after the servicio, so the images deleted with it have a DeletedAt at
        // or after the servicio's; images removed earlier (e.g. by an update) are older and stay deleted.
        if (servicio.DeletedAt is { } deletedAt)
        {
            foreach (var imagen in await _uow.Servicios.GetImagenesDeletedSinceForUpdateAsync(servicio.Id, deletedAt))
            {
                imagen.IsDeleted = false;
                imagen.DeletedAt = null;
            }
        }

        servicio.IsDeleted = false;
        servicio.DeletedAt = null;
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

public class ReorderServicioImagenesHandler : IRequestHandler<ReorderServicioImagenesCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public ReorderServicioImagenesHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<bool> Handle(ReorderServicioImagenesCommand request, CancellationToken ct)
    {
        if (await _uow.Servicios.CountAsync(s => s.Id == request.ServicioId) == 0) return false;

        var imageIds = request.Orden.Select(o => o.Id).Distinct().ToList();
        var images = await _uow.Servicios.GetImagenesForUpdateAsync(request.ServicioId, imageIds);
        // Every id must be one of the servicio's images; otherwise nothing changes.
        if (images.Count != imageIds.Count) return false;

        foreach (var item in request.Orden)
        {
            images.Single(i => i.Id == item.Id).Orden = item.Orden;
        }

        await _uow.SaveChangesAsync(ct);
        return true;
    }
}
