namespace Samaipata.Core.Entities;

public class BusquedaFallida : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Termino { get; set; } = string.Empty;
    public string? SessionId { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }
    public int Conteo { get; set; } = 1;
    public bool Atendida { get; set; } = false;
    public DateTime? FechaAtencion { get; set; }
    public string? NotasAdmin { get; set; }
}
