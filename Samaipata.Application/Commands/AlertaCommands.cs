using MediatR;
using Samaipata.Application.Interfaces;
using Samaipata.Application.DTOs;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Commands;

public record GetAlertasActivasQuery : IRequest<List<AlertaReadDto>>, ICacheableQuery<List<AlertaReadDto>>
{
    public string CacheKey => "alertas:activas";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(1);
}

public record GetAllAlertasQuery : IRequest<List<AlertaReadDto>>, ICacheableQuery<List<AlertaReadDto>>
{
    public string CacheKey => "alertas:all";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(1);
}
public record GetAlertaByIdQuery(Guid Id) : IRequest<AlertaReadDto?>;
public record CreateAlertaCommand(string Titulo, string Descripcion, int Tipo, int Severidad, string? ZonaAfectada, string? FechaFin, string CreadoPor) : IRequest<AlertaMutationResult>;
public record DesactivarAlertaCommand(Guid Id) : IRequest<AlertaMutationResult>;
public record DeleteAlertaCommand(Guid Id) : IRequest<AlertaMutationResult>;
public record BroadcastAlertaCommand(BroadcastAlertaDto Dto) : IRequest<AlertaMutationResult>;

public class AlertaMutationResult
{
    public bool Success { get; set; }
    public string? Action { get; set; }
    public AlertaReadDto? Data { get; set; }
    public Guid? DeletedId { get; set; }
    public string? ErrorMessage { get; set; }
}

public class AlertaReadDto
{
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public int TipoValor { get; set; }
    public string Severidad { get; set; } = string.Empty;
    public int SeveridadValor { get; set; }
    public string? ZonaAfectada { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public bool Activa { get; set; }
    public string? CreadaPor { get; set; }
    public DateTime CreatedAt { get; set; }
}
