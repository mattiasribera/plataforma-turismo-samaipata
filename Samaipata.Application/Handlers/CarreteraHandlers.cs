using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;
using Samaipata.Application.Notifications;

namespace Samaipata.Application.Handlers;

public class GetPuntosReferenciaHandler : IRequestHandler<GetPuntosReferenciaQuery, List<PuntoReferenciaDto>>
{
    private readonly IPuntoReferenciaRepository _repo;

    public GetPuntosReferenciaHandler(IPuntoReferenciaRepository repo) => _repo = repo;

    public async Task<List<PuntoReferenciaDto>> Handle(GetPuntosReferenciaQuery request, CancellationToken ct)
    {
        var puntos = await _repo.GetAllAsync();
        return puntos.Select(p => new PuntoReferenciaDto
        {
            Id = p.Id,
            Nombre = p.Nombre,
            Tipo = p.Tipo.ToString(),
            Tramo = p.Tramo,
            Ruta = p.Ruta,
            Vigente = p.Vigente,
            Latitud = p.Latitud,
            Longitud = p.Longitud,
            FotoUrl = p.FotoUrl
        }).ToList();
    }
}

public class GetIncidentesGeoJsonHandler : IRequestHandler<GetIncidentesGeoJsonQuery, GeoJsonFeatureCollection>
{
    private readonly IIncidenteRepository _repo;

    public GetIncidentesGeoJsonHandler(IIncidenteRepository repo) => _repo = repo;

    public async Task<GeoJsonFeatureCollection> Handle(GetIncidentesGeoJsonQuery request, CancellationToken ct)
    {
        var incidentes = await _repo.GetFilteredAsync(request.NivelMin, request.Ruta);

        return new GeoJsonFeatureCollection
        {
            Type = "FeatureCollection",
            Features = incidentes.Select(i => new GeoJsonFeature
            {
                Type = "Feature",
                Geometry = new GeoJsonGeometry
                {
                    Type = "Point",
                    Coordinates = new[] { (double)i.Longitud, (double)i.Latitud }
                },
                Properties = new GeoJsonProperties
                {
                    Id = i.Id,
                    Ruta = i.Ruta,
                    Tramo = i.Tramo,
                    Zona = i.Zona,
                    Sector = i.Sector,
                    NivelAlerta = i.NivelAlerta,
                    Estado = i.Estado,
                    Evento = i.Evento,
                    Clima = i.Clima,
                    Descripcion = i.Descripcion,
                    HorarioCorte = i.HorarioCorte,
                    Desvio = i.Desvio,
                    FotoUrl = i.FotoUrl,
                    FechaIncidente = i.FechaIncidente,
                    FechaActualizacion = i.FechaActualizacion,
                    Latitud = i.Latitud,
                    Longitud = i.Longitud
                }
            }).ToList()
        };
    }
}

// ── Road status (formerly CarreteraService) ──────────────────

public class GetEstadoCarreteraHandler : IRequestHandler<GetEstadoCarreteraQuery, EstadoCarreteraDto>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(30);

    private readonly IUnitOfWork _uow;
    private readonly IEstadoCarreteraCache _cache;

    public GetEstadoCarreteraHandler(IUnitOfWork uow, IEstadoCarreteraCache cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<EstadoCarreteraDto> Handle(GetEstadoCarreteraQuery request, CancellationToken ct)
    {
        var cached = await _cache.GetAsync();
        if (cached is not null)
            return cached;

        var estado = await _uow.EstadoCarretera.GetOrCreateAsync();
        var dto = CarreteraMapping.ToDto(estado);
        await _cache.SetAsync(dto, CacheTtl);
        return dto;
    }
}

public class GetEstadoCarreteraConTramosHandler : IRequestHandler<GetEstadoCarreteraConTramosQuery, EstadoCarreteraResponseDto>
{
    private readonly IUnitOfWork _uow;

    public GetEstadoCarreteraConTramosHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<EstadoCarreteraResponseDto> Handle(GetEstadoCarreteraConTramosQuery request, CancellationToken ct) =>
        CarreteraMapping.ToResponseDto(await _uow.EstadoCarretera.GetOrCreateAsync());
}

public class GetCarreteraSummaryHandler : IRequestHandler<GetCarreteraSummaryQuery, CarreteraSummaryDto>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private readonly IUnitOfWork _uow;
    private readonly ICarreteraSummaryCache _cache;

    public GetCarreteraSummaryHandler(IUnitOfWork uow, ICarreteraSummaryCache cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<CarreteraSummaryDto> Handle(GetCarreteraSummaryQuery request, CancellationToken ct)
    {
        if (_cache.TryGet(out var cached))
            return cached!;

        var estado = CarreteraMapping.ToResponseDto(await _uow.EstadoCarretera.GetOrCreateAsync());
        var summary = new CarreteraSummaryDto
        {
            Status = CarreteraMapping.ToStatus(estado.NivelAlertaGeneral),
            Reason = estado.MensajeGeneral,
            IsManual = estado.ActualizadoPor == "Manual",
            NivelAlerta = estado.NivelAlertaGeneral,
            LastUpdate = estado.FechaActualizacion,
            ActualizadoPor = estado.ActualizadoPor
        };

        _cache.Set(summary, CacheTtl);
        return summary;
    }
}

public class UpdateEstadoCarreteraHandler : IRequestHandler<UpdateEstadoCarreteraCommand, EstadoCarreteraDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IEstadoCarreteraCache _cache;
    private readonly IBackgroundWork _background;
    private readonly IPublisher _publisher;
    private readonly ILogger<UpdateEstadoCarreteraHandler> _logger;

    public UpdateEstadoCarreteraHandler(
        IUnitOfWork uow,
        IEstadoCarreteraCache cache,
        IBackgroundWork background,
        IPublisher publisher,
        ILogger<UpdateEstadoCarreteraHandler> logger)
    {
        _uow = uow;
        _cache = cache;
        _background = background;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<EstadoCarreteraDto> Handle(UpdateEstadoCarreteraCommand request, CancellationToken ct)
    {
        var estado = await _uow.EstadoCarretera.GetOrCreateAsync();

        // Manual override: the human admin always wins over ABC.
        estado.TieneOverrideManual = true;
        estado.OverridePor = request.ActualizadoPor;
        estado.OverrideFecha = DateTime.UtcNow;
        estado.OverrideNivel = (NivelAlerta)request.NivelAlerta;
        estado.OverrideZona = null; // general override
        estado.OverrideReason = request.OverrideReason;

        // Override expiry (6 hours when not given).
        estado.OverrideExpira = request.OverrideExpiresAt ?? DateTime.UtcNow.AddHours(6);

        estado.NivelAlerta = (NivelAlerta)request.NivelAlerta;
        estado.MensajeDetalle = request.MensajeDetalle;
        // Omitting TramosJson means "keep the per-section status"; never wipe it.
        if (request.TramosJson is not null)
            estado.TramosJson = request.TramosJson;
        estado.FechaActualizacion = DateTime.UtcNow;
        estado.ActualizadoPor = request.ActualizadoPor;

        await _uow.SaveChangesAsync();
        await _cache.RemoveAsync();

        var resultado = CarreteraMapping.ToDto(estado);

        // Push alert for level >= 2: fire-and-forget in its own scope; failures are logged.
        var nivel = (NivelAlerta)request.NivelAlerta;
        if (nivel >= NivelAlerta.Precaucion)
        {
            var titulo = nivel == NivelAlerta.Cerrado ? "🔴 Carretera Cerrada" : "🟡 Precaución en la Carretera";
            var cuerpo = request.MensajeDetalle;
            _ = _background.Run<IPushNotificationService>("push notification de carretera",
                push => push.SendRoadAlertAsync(nivel, titulo, cuerpo, zona: null));
        }

        // Audit trail of the manual intervention.
        _logger.LogInformation(
            "OVERRIDE MANUAL [{Rol}]: {Email} estableció nivel {Nivel} (expira {Expiracion}). Razón: {Razon}",
            request.Rol ?? "Unknown", request.ActualizadoPor, request.NivelAlerta, estado.OverrideExpira, estado.OverrideReason ?? "N/A");

        await _publisher.Publish(new CarreteraCacheInvalidatedNotification());
        return resultado;
    }
}

public class UpdateCarreteraTramosHandler : IRequestHandler<UpdateCarreteraTramosCommand, EstadoCarreteraResponseDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IEstadoCarreteraCache _cache;
    private readonly IBackgroundWork _background;
    private readonly IPublisher _publisher;
    private readonly ILogger<UpdateCarreteraTramosHandler> _logger;

    public UpdateCarreteraTramosHandler(
        IUnitOfWork uow,
        IEstadoCarreteraCache cache,
        IBackgroundWork background,
        IPublisher publisher,
        ILogger<UpdateCarreteraTramosHandler> logger)
    {
        _uow = uow;
        _cache = cache;
        _background = background;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<EstadoCarreteraResponseDto> Handle(UpdateCarreteraTramosCommand request, CancellationToken ct)
    {
        var dto = request.Datos;
        var estado = await _uow.EstadoCarretera.GetOrCreateAsync();

        // Manual override per section.
        estado.TieneOverrideManual = dto.ManualOverrideEnabled;
        estado.OverridePor = request.ActualizadoPor;
        estado.OverrideFecha = DateTime.UtcNow;
        estado.OverrideZona = dto.Tramos.FirstOrDefault()?.Zona; // first section sent
        estado.OverrideExpira = dto.OverrideExpiresAt ?? DateTime.UtcNow.AddHours(6);
        estado.OverrideReason = dto.OverrideReason ?? dto.MensajeGeneral;

        var tramos = CarreteraMapping.ParseTramosJson(estado.TramosJson);

        // Section levels (1-3) and a non-empty list are enforced by the API request validator
        // (UpdateCarreteraTramosDtoValidator) before this command is sent.
        foreach (var tramoDto in dto.Tramos)
        {
            if (!tramos.ContainsKey(tramoDto.Zona))
            {
                tramos[tramoDto.Zona] = new CarreteraTramoData();
            }

            // A section at level >= 2 records a section-specific override.
            if (tramoDto.NivelAlerta >= 2)
            {
                estado.OverrideNivel = (NivelAlerta)tramoDto.NivelAlerta;
                estado.OverrideZona = tramoDto.Zona;

                _logger.LogInformation(
                    "OVERRIDE MANUAL [{Rol}]: {Email} estableció {Zona} en nivel {Nivel} (expira {Expiracion}). Razón: {Razon}",
                    request.Rol ?? "Unknown", request.ActualizadoPor, tramoDto.Zona, tramoDto.NivelAlerta, estado.OverrideExpira, estado.OverrideReason ?? "N/A");
            }

            tramos[tramoDto.Zona].NivelAlerta = tramoDto.NivelAlerta;
            tramos[tramoDto.Zona].Mensaje = tramoDto.Mensaje;
        }

        estado.TramosJson = JsonSerializer.Serialize(tramos);
        estado.MensajeGeneral = dto.MensajeGeneral ?? estado.MensajeGeneral;
        estado.FechaActualizacion = DateTime.UtcNow;
        estado.ActualizadoPor = request.ActualizadoPor;

        // General level = most critical section (the list is never empty: see the validator note above).
        var maxNivel = tramos.Values.Max(t => t.NivelAlerta);
        estado.NivelAlerta = (NivelAlerta)maxNivel;

        await _uow.SaveChangesAsync();
        await _cache.RemoveAsync();

        var resultado = CarreteraMapping.ToResponseDto(estado);

        // Push alert for level >= 2: fire-and-forget in its own scope; failures are logged. The values are read
        // now, not from the request-scoped entity inside the background work.
        if (estado.NivelAlerta >= NivelAlerta.Precaucion)
        {
            var nivel = estado.NivelAlerta;
            var titulo = nivel == NivelAlerta.Cerrado ? "🔴 Carretera Cerrada" : "🟡 Precaución en la Carretera";
            var cuerpo = estado.MensajeDetalle;
            var zona = estado.OverrideZona;
            _ = _background.Run<IPushNotificationService>("push notification de carretera (tramos)",
                push => push.SendRoadAlertAsync(nivel, titulo, cuerpo, zona));
        }

        await _publisher.Publish(new CarreteraCacheInvalidatedNotification());
        return resultado;
    }
}

public class GetAbcEstadoHandler : IRequestHandler<GetAbcEstadoQuery, object?>
{
    private readonly IAbcCarreteraClient _client;

    public GetAbcEstadoHandler(IAbcCarreteraClient client) => _client = client;

    public Task<object?> Handle(GetAbcEstadoQuery request, CancellationToken ct) => _client.GetEstadoAsync();
}

public class GetAbcGeoJsonHandler : IRequestHandler<GetAbcGeoJsonQuery, object?>
{
    private readonly IAbcCarreteraClient _client;

    public GetAbcGeoJsonHandler(IAbcCarreteraClient client) => _client = client;

    public Task<object?> Handle(GetAbcGeoJsonQuery request, CancellationToken ct) => _client.GetGeoJsonRuta7Async();
}

public class GetAbcSyncStatusHandler : IRequestHandler<GetAbcSyncStatusQuery, AbcSyncStatusDto>
{
    private readonly IAbcSyncStatusReader _reader;

    public GetAbcSyncStatusHandler(IAbcSyncStatusReader reader) => _reader = reader;

    public Task<AbcSyncStatusDto> Handle(GetAbcSyncStatusQuery request, CancellationToken ct) =>
        Task.FromResult(_reader.GetSnapshot());
}

/// <summary>Road status mapping shared by the Carretera handlers.</summary>
public static class CarreteraMapping
{
    /// <summary>The six RN7 sections, in route order (Santa Cruz to Samaipata).</summary>
    public static readonly IReadOnlyList<string> ZonaIds = new[]
    {
        "sc-la-guardia",
        "la-guardia-el-torno",
        "el-torno-angostura",
        "angostura-bermejo",
        "bermejo-cuevas",
        "cuevas-samaipata"
    };

    /// <summary>Public status label: 3 Cerrado, 2 Precaución, anything else Libre.</summary>
    public static string ToStatus(int nivelAlerta) => nivelAlerta switch
    {
        3 => "Cerrado",
        2 => "Precaución",
        _ => "Libre"
    };

    public static EstadoCarreteraDto ToDto(EstadoCarretera e) => new()
    {
        Id = e.Id,
        NivelAlerta = e.NivelAlerta,
        MensajeDetalle = e.MensajeDetalle,
        FechaActualizacion = e.FechaActualizacion,
        ActualizadoPor = e.ActualizadoPor,
        TramosJson = e.TramosJson
    };

    /// <summary>Maps the row to the per-section response; unknown stored zones are dropped, missing ones are level 1.</summary>
    public static EstadoCarreteraResponseDto ToResponseDto(EstadoCarretera e)
    {
        var tramos = ParseTramosJson(e.TramosJson);
        var tramosDto = ZonaIds.Select(zona => new TramoEstadoDto
        {
            Zona = zona,
            NivelAlerta = tramos.ContainsKey(zona) ? tramos[zona].NivelAlerta : 1,
            Mensaje = tramos.ContainsKey(zona) ? tramos[zona].Mensaje : null
        }).ToList();

        return new EstadoCarreteraResponseDto
        {
            NivelAlertaGeneral = (int)e.NivelAlerta,
            MensajeGeneral = e.MensajeDetalle,
            FechaActualizacion = e.FechaActualizacion,
            ActualizadoPor = e.ActualizadoPor,
            Tramos = tramosDto
        };
    }

    /// <summary>Parses the stored <c>TramosJson</c>; empty or malformed JSON yields an empty map.</summary>
    internal static Dictionary<string, CarreteraTramoData> ParseTramosJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, CarreteraTramoData>();

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, CarreteraTramoData>>(json)
                   ?? new Dictionary<string, CarreteraTramoData>();
        }
        catch
        {
            return new Dictionary<string, CarreteraTramoData>();
        }
    }
}

/// <summary>
/// Stored per-section entry of <c>EstadoCarretera.TramosJson</c>, serialized with default options as
/// <c>{"NivelAlerta":n,"Mensaje":...}</c>. The ABC sync worker reads and writes the same shape.
/// </summary>
internal sealed class CarreteraTramoData
{
    public int NivelAlerta { get; set; } = 1;
    public string? Mensaje { get; set; }
}
