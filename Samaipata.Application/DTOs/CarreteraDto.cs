using Samaipata.Core.Entities;

namespace Samaipata.Application.DTOs;

/// <summary>Flat road status (legacy <c>GET api/carretera</c> and the PUT estado response).</summary>
public class EstadoCarreteraDto
{
    public int Id { get; set; }
    public NivelAlerta NivelAlerta { get; set; }
    public string? MensajeDetalle { get; set; }
    public DateTime FechaActualizacion { get; set; }
    public string? ActualizadoPor { get; set; }
    public string? TramosJson { get; set; }
}

/// <summary>Public road summary (<c>GET api/v1/carretera/summary</c>).</summary>
public class CarreteraSummaryDto
{
    public string Status { get; set; } = "Libre";
    public string? Reason { get; set; }
    public bool IsManual { get; set; }
    public int NivelAlerta { get; set; } = 1;
    public DateTime? LastUpdate { get; set; }
    public string? ActualizadoPor { get; set; }
}

/// <summary>Response of <c>GET api/v1/carretera/abc/sync-status</c>: the in-memory ABC sync worker state.</summary>
public sealed record AbcSyncStatusDto(
    bool Available,
    DateTime? LastAttemptUtc,
    DateTime? LastSuccessUtc,
    string? LastError,
    int ConsecutiveFailures,
    DateTime? NextAttemptUtc);

public class TramoEstadoDto
{
    public string Zona { get; set; } = string.Empty;
    public int NivelAlerta { get; set; } = 1;
    public string? Mensaje { get; set; }
}

public class EstadoCarreteraResponseDto
{
    public int NivelAlertaGeneral { get; set; } = 1;
    public string? MensajeGeneral { get; set; }
    public DateTime FechaActualizacion { get; set; } = DateTime.UtcNow;
    public string? ActualizadoPor { get; set; }
    public List<TramoEstadoDto> Tramos { get; set; } = new();
}

public class UpdateTramoEstadoDto
{
    public string Zona { get; set; } = string.Empty;
    public int NivelAlerta { get; set; } = 1;
    public string? Mensaje { get; set; }
}

public class UpdateCarreteraTramosDto
{
    public List<UpdateTramoEstadoDto> Tramos { get; set; } = new();
    public string? MensajeGeneral { get; set; }
    
    /// Toggle global para activar/desactivar override manual
    public bool ManualOverrideEnabled { get; set; } = false;
    
    /// Fecha de expiración del override (UTC). NULL = sin expiración
    public DateTime? OverrideExpiresAt { get; set; }
    
    /// Razón/motivo del override (obligatorio si ManualOverrideEnabled = true)
    public string? OverrideReason { get; set; }
}
