using MediatR;

namespace Samaipata.Application.Commands;

public record SubscribePushCommand(string Endpoint, string P256DH, string Auth, string? ZonaPreferida) : IRequest;
public record UnsubscribePushCommand(string Endpoint) : IRequest;
public record GetPushStatsQuery : IRequest<PushStatsResult>;

public class PushStatsResult
{
    public int Total { get; set; }
    public int Activos { get; set; }
    public int Fallidos { get; set; }
    public List<PushLogEntry> UltimosLogs { get; set; } = new();
}

public class PushLogEntry
{
    public string? Tipo { get; set; }
    public string? Titulo { get; set; }
    public int? Suscriptores { get; set; }
    public int? Exitosos { get; set; }
    public int? Fallidos { get; set; }
    public DateTime CreadoEn { get; set; }
}
