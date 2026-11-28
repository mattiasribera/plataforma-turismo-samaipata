namespace Samaipata.Core.Interfaces;

public interface IAuditService
{
    Task LogAsync(string accion, string entidad, object? entidadId = null,
                  object? antes = null, object? despues = null);
}
