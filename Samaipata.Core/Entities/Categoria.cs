namespace Samaipata.Core.Entities;

public class Categoria : BaseEntity
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Icono { get; set; }
    public string? Color { get; set; }
    public string Tipo { get; set; } = "Atractivo";
    public int OrdenDisplay { get; set; } = 0;
    public bool EsActiva { get; set; } = true;

    public ICollection<Atractivo>? Atractivos { get; set; }
    public ICollection<Servicio>? Servicios { get; set; }
}
