namespace Samaipata.Core.Entities;

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UsuarioId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public Guid? EntidadId { get; set; }
    public string? DetallesAntes { get; set; }
    public string? DetallesDespues { get; set; }
    public string DireccionIp { get; set; } = string.Empty;
    public string? Navegador { get; set; }
    public string? Resultado { get; set; }
    public string? EmailIntentado { get; set; }
    public string? MensajeError { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
}
