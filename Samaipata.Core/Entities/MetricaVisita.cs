namespace Samaipata.Core.Entities;

public class MetricaVisita : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EntidadId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
}
