using MediatR;
using Microsoft.Extensions.Logging;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>Entity to DTO mapping for the DatosUtiles vertical.</summary>
public static class DatoUtilMapping
{
    /// <summary>Read projection shared by the list, get-by-id and create responses.</summary>
    public static DatoUtilReadDto ToReadDto(DatoUtil d) => new()
    {
        Id = d.Id,
        Categoria = d.Categoria,
        Titulo = d.Titulo,
        Descripcion = d.Descripcion,
        Valor = d.Valor,
        Icono = d.Icono,
        Telefono = d.Telefono,
        Latitud = d.Latitud,
        Longitud = d.Longitud,
        OrdenDisplay = d.OrdenDisplay,
        EsActivo = d.EsActivo,
        EsEmergencia = d.EsEmergencia
    };

    public static ContactoEmergenciaDto ToEmergenciaDto(DatoUtil d) => new()
    {
        Id = d.Id,
        Categoria = d.Categoria,
        Nombre = d.Titulo,
        Descripcion = d.Descripcion,
        Telefono = d.Telefono ?? string.Empty,
        Icono = d.Icono,
        Latitud = d.Latitud,
        Longitud = d.Longitud,
        Direccion = null,
        OrdenDisplay = d.OrdenDisplay
    };

    public static void Apply(DatoUtil d, DatoUtilFields f)
    {
        d.Categoria = f.Categoria;
        d.Titulo = f.Titulo;
        d.Descripcion = f.Descripcion;
        d.Valor = f.Valor;
        d.Icono = f.Icono;
        d.Telefono = f.Telefono;
        d.Latitud = f.Latitud;
        d.Longitud = f.Longitud;
        d.OrdenDisplay = f.OrdenDisplay;
        d.EsActivo = f.EsActivo;
        d.EsEmergencia = f.EsEmergencia;
    }
}

public class GetDatosUtilesHandler : IRequestHandler<GetDatosUtilesQuery, PagedResult<DatoUtilReadDto>>
{
    private readonly IUnitOfWork _uow;

    public GetDatosUtilesHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResult<DatoUtilReadDto>> Handle(GetDatosUtilesQuery request, CancellationToken ct)
    {
        var (items, total) = await _uow.DatosUtiles.GetActivePagedAsync(
            request.Categoria, request.Search, request.SortBy, request.Descending, request.Page, request.PageSize,
            request.IncludeInactive);

        return new PagedResult<DatoUtilReadDto>(
            items.Select(DatoUtilMapping.ToReadDto).ToList(), total, request.Page, request.PageSize);
    }
}

public class GetDatoUtilCategoriasHandler : IRequestHandler<GetDatoUtilCategoriasQuery, List<string>>
{
    private readonly IUnitOfWork _uow;

    public GetDatoUtilCategoriasHandler(IUnitOfWork uow) => _uow = uow;

    public Task<List<string>> Handle(GetDatoUtilCategoriasQuery request, CancellationToken ct) =>
        _uow.DatosUtiles.GetActiveCategoriasAsync();
}

public class GetDatoUtilByIdHandler : IRequestHandler<GetDatoUtilByIdQuery, DatoUtilReadDto?>
{
    private readonly IUnitOfWork _uow;

    public GetDatoUtilByIdHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<DatoUtilReadDto?> Handle(GetDatoUtilByIdQuery request, CancellationToken ct)
    {
        var dato = await _uow.DatosUtiles.GetByIdAsync(request.Id);
        if (dato == null || (!dato.EsActivo && !request.IncludeInactive)) return null;
        return DatoUtilMapping.ToReadDto(dato);
    }
}

public class CreateDatoUtilHandler : IRequestHandler<CreateDatoUtilCommand, DatoUtilReadDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IEmergencyContactsCache _cache;

    public CreateDatoUtilHandler(IUnitOfWork uow, IEmergencyContactsCache cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<DatoUtilReadDto> Handle(CreateDatoUtilCommand request, CancellationToken ct)
    {
        var dato = new DatoUtil
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        DatoUtilMapping.Apply(dato, request.Fields);

        await _uow.DatosUtiles.AddAsync(dato);
        await _uow.SaveChangesAsync(ct);

        if (dato.EsEmergencia)
        {
            _cache.Invalidate();
        }

        return DatoUtilMapping.ToReadDto(dato);
    }
}

public class UpdateDatoUtilHandler : IRequestHandler<UpdateDatoUtilCommand, bool>
{
    private readonly IUnitOfWork _uow;
    private readonly IEmergencyContactsCache _cache;

    public UpdateDatoUtilHandler(IUnitOfWork uow, IEmergencyContactsCache cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<bool> Handle(UpdateDatoUtilCommand request, CancellationToken ct)
    {
        var dato = await _uow.DatosUtiles.GetByIdAsync(request.Id);
        if (dato == null) return false;

        // An emergency contact before or after the change means the cached list may be stale.
        var eraEmergencia = dato.EsEmergencia;
        DatoUtilMapping.Apply(dato, request.Fields);
        dato.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);

        if (eraEmergencia || dato.EsEmergencia)
        {
            _cache.Invalidate();
        }

        return true;
    }
}

public class DeleteDatoUtilHandler : IRequestHandler<DeleteDatoUtilCommand, bool>
{
    private readonly IUnitOfWork _uow;
    private readonly IEmergencyContactsCache _cache;

    public DeleteDatoUtilHandler(IUnitOfWork uow, IEmergencyContactsCache cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<bool> Handle(DeleteDatoUtilCommand request, CancellationToken ct)
    {
        var dato = await _uow.DatosUtiles.GetByIdAsync(request.Id);
        // An already inactive entry is not found: there is nothing left to deactivate.
        if (dato == null || !dato.EsActivo) return false;

        dato.EsActivo = false;
        dato.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);

        _cache.Invalidate();
        return true;
    }
}

public class GetContactosEmergenciaHandler : IRequestHandler<GetContactosEmergenciaQuery, EmergenciaResponseDto>
{
    private const int CacheDurationMinutes = 60;

    private readonly IUnitOfWork _uow;
    private readonly IEmergencyContactsCache _cache;
    private readonly ILogger<GetContactosEmergenciaHandler> _logger;

    public GetContactosEmergenciaHandler(IUnitOfWork uow, IEmergencyContactsCache cache, ILogger<GetContactosEmergenciaHandler> logger)
    {
        _uow = uow;
        _cache = cache;
        _logger = logger;
    }

    public async Task<EmergenciaResponseDto> Handle(GetContactosEmergenciaQuery request, CancellationToken ct)
    {
        if (_cache.TryGet(out var cached))
        {
            _logger.LogDebug("Contactos de emergencia obtenidos desde caché");
            return cached!;
        }

        var contactos = await _uow.DatosUtiles.GetActiveEmergencyContactsAsync();

        var response = new EmergenciaResponseDto
        {
            LastUpdated = DateTime.UtcNow,
            Hospitales = contactos.Where(c => Is(c, "Hospital")).Select(DatoUtilMapping.ToEmergenciaDto).ToList(),
            Policia = contactos.Where(c => Is(c, "Policia") || Is(c, "Policía")).Select(DatoUtilMapping.ToEmergenciaDto).ToList(),
            Farmacias = contactos.Where(c => Is(c, "Farmacia")).Select(DatoUtilMapping.ToEmergenciaDto).ToList(),
            Otros = contactos
                .Where(c => !Is(c, "Hospital") && !Is(c, "Policia") && !Is(c, "Policía") && !Is(c, "Farmacia"))
                .Select(DatoUtilMapping.ToEmergenciaDto).ToList()
        };

        _cache.Set(response, TimeSpan.FromMinutes(CacheDurationMinutes));
        _logger.LogDebug("Contactos de emergencia cargados en caché por {Duracion} minutos", CacheDurationMinutes);

        return response;
    }

    private static bool Is(DatoUtil d, string categoria) =>
        d.Categoria.Equals(categoria, StringComparison.OrdinalIgnoreCase);
}
