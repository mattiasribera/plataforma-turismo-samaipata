using MediatR;

namespace Samaipata.Application.Commands;

/// <summary>
/// Records one web interaction (WhatsApp or call click) as a <c>MetricaVisita</c>. Returns <c>false</c> when no
/// servicio/atractivo of <paramref name="TipoEntidad"/> with that id exists or it is soft-deleted; inactive
/// entities are still recorded.
/// </summary>
public record RegistrarInteraccionCommand(Guid EntidadId, string TipoEntidad, string Accion) : IRequest<bool>;
