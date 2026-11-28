namespace Samaipata.Core.Entities;

public class Ubicacion : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? Direccion { get; set; }

    public ICollection<Atractivo>? Atractivos { get; set; }
    public ICollection<Servicio>? Servicios { get; set; }
}
