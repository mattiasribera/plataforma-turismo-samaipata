using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IAuditLogRepository : IRepository<AuditLog>
{
    /// <summary>
    /// One page of audit entries, newest first. <paramref name="usuarioEmail"/> and <paramref name="entidad"/> are
    /// case-insensitive contains filters; <paramref name="accion"/> is an exact match. Blank filters are ignored.
    /// </summary>
    /// <returns>The page items and the total number of matching entries.</returns>
    Task<(List<AuditLog> Items, int TotalCount)> GetActividadPagedAsync(
        string? usuarioEmail, string? accion, string? entidad, int page, int pageSize);

    /// <summary>
    /// One page of audit entries for the access log, newest first. <paramref name="email"/> is a case-insensitive
    /// contains filter over <c>EmailIntentado</c>; <paramref name="soloFallidos"/> keeps <c>Resultado == "Fallido"</c>
    /// and <paramref name="soloExitos"/> keeps <c>Resultado == "Exito"</c> (both together match nothing).
    /// </summary>
    /// <returns>The page items and the total number of matching entries.</returns>
    Task<(List<AuditLog> Items, int TotalCount)> GetAccesosPagedAsync(
        string? email, bool soloFallidos, bool soloExitos, int page, int pageSize);
}
