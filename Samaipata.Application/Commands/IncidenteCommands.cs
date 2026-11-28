using MediatR;
using Samaipata.Application.Interfaces;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Commands;

public record GetIncidentesQuery : IRequest<List<IncidenteDto>>, ICacheableQuery<List<IncidenteDto>>
{
    public string CacheKey => "incidentes:all";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(1);
}

public record GetIncidenteByIdQuery(int Id) : IRequest<IncidenteDto?>;
public record CreateIncidenteCommand(CreateIncidenteData Data, string Email) : IRequest<IncidenteMutationResult>;
public record UpdateIncidenteCommand(int Id, UpdateIncidenteData Data) : IRequest<IncidenteMutationResult>;
public record DeleteIncidenteCommand(int Id) : IRequest<IncidenteMutationResult>;

public enum MutationAction { None, Created, Updated, Deleted }

public class IncidenteMutationResult
{
    public bool Success { get; set; }
    public MutationAction Action { get; set; }
    public IncidenteDto? Data { get; set; }
    public int? DeletedId { get; set; }
    public string? ErrorMessage { get; set; }
}

public class IncidenteDto
{
    public int Id { get; set; }
    public string Ruta { get; set; } = string.Empty;
    public string Tramo { get; set; } = string.Empty;
    public string Zona { get; set; } = string.Empty;
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
    public string Sector { get; set; } = string.Empty;
    public string ProgInicio { get; set; } = string.Empty;
    public int NivelAlerta { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string Evento { get; set; } = string.Empty;
    public string Clima { get; set; } = string.Empty;
    public string? HorarioCorte { get; set; }
    public string? Desvio { get; set; }
    public string? Descripcion { get; set; }
    public string? FotoUrl { get; set; }
    public DateTime FechaIncidente { get; set; }
    public DateTime FechaActualizacion { get; set; }
    public string Fuente { get; set; } = string.Empty;
    public bool IsManual { get; set; }
    public string? CreadoPor { get; set; }
}

public class CreateIncidenteData
{
    public string Ruta { get; set; } = "0007";
    public string Tramo { get; set; } = string.Empty;
    public string Zona { get; set; } = string.Empty;
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
    public string Sector { get; set; } = string.Empty;
    public string ProgInicio { get; set; } = string.Empty;
    public int NivelAlerta { get; set; } = 1;
    public string Estado { get; set; } = "A";
    public string Evento { get; set; } = string.Empty;
    public string Clima { get; set; } = string.Empty;
    public string? HorarioCorte { get; set; }
    public string? Desvio { get; set; }
    public string? Descripcion { get; set; }
    public string? FotoUrl { get; set; }
    public DateTime? FechaIncidente { get; set; }
}

public class UpdateIncidenteData
{
    public string Ruta { get; set; } = "0007";
    public string Tramo { get; set; } = string.Empty;
    public string Zona { get; set; } = string.Empty;
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
    public string Sector { get; set; } = string.Empty;
    public string ProgInicio { get; set; } = string.Empty;
    public int NivelAlerta { get; set; } = 1;
    public string Estado { get; set; } = "A";
    public string Evento { get; set; } = string.Empty;
    public string Clima { get; set; } = string.Empty;
    public string? HorarioCorte { get; set; }
    public string? Desvio { get; set; }
    public string? Descripcion { get; set; }
    public string? FotoUrl { get; set; }
    public DateTime? FechaIncidente { get; set; }
}
