using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

public record GetPuntosReferenciaQuery : IRequest<List<PuntoReferenciaDto>>;

public record GetIncidentesGeoJsonQuery(int? NivelMin, string? Ruta) : IRequest<GeoJsonFeatureCollection>;

/// <summary>Flat road status for the legacy <c>GET api/carretera</c>; served from <c>IEstadoCarreteraCache</c> (30 s).</summary>
public record GetEstadoCarreteraQuery : IRequest<EstadoCarreteraDto>;

/// <summary>Road status with the six sections in route order (uncached).</summary>
public record GetEstadoCarreteraConTramosQuery : IRequest<EstadoCarreteraResponseDto>;

/// <summary>Public road summary; served from <c>ICarreteraSummaryCache</c> (5 min).</summary>
public record GetCarreteraSummaryQuery : IRequest<CarreteraSummaryDto>;

/// <summary>
/// Manual override of the general road status. Request validation (NivelAlerta 1-3, text lengths) runs in the
/// controller before sending, because it answers <c>ValidationProblemDetails</c>.
/// </summary>
public record UpdateEstadoCarreteraCommand(
    int NivelAlerta,
    string? MensajeDetalle,
    string? TramosJson,
    string? OverrideReason,
    DateTime? OverrideExpiresAt,
    string? ActualizadoPor,
    string? Rol) : IRequest<EstadoCarreteraDto>;

/// <summary>
/// Updates individual road sections. The API validates the request first (UpdateCarreteraTramosDtoValidator:
/// at least one section, each level 1-3); the handler does not re-check it.
/// </summary>
public record UpdateCarreteraTramosCommand(
    UpdateCarreteraTramosDto Datos,
    string? ActualizadoPor,
    string? Rol) : IRequest<EstadoCarreteraResponseDto>;

/// <summary>Raw ABC road status; null when ABC is unavailable.</summary>
public record GetAbcEstadoQuery : IRequest<object?>;

/// <summary>Raw ABC GeoJSON of route 7; null when ABC is unavailable.</summary>
public record GetAbcGeoJsonQuery : IRequest<object?>;

/// <summary>In-memory state of the ABC sync worker.</summary>
public record GetAbcSyncStatusQuery : IRequest<AbcSyncStatusDto>;
