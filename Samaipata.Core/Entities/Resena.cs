namespace Samaipata.Core.Entities;

public class Resena : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AtractivoId { get; set; }
    public Atractivo? Atractivo { get; set; }
    public string NombreAutor { get; set; } = string.Empty;
    public string? PaisOrigen { get; set; }
    public int Puntuacion { get; set; }
    public string Comentario { get; set; } = string.Empty;
    public string Idioma { get; set; } = "es";
    public bool EsAprobada { get; set; } = true;
    public DateTime FechaResena { get; set; } = DateTime.UtcNow;
    public string? IpOrigen { get; set; }
}
