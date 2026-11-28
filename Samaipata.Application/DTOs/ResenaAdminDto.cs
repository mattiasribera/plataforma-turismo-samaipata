namespace Samaipata.Application.DTOs;

public class ResenaAdminDto
{
    public Guid Id { get; set; }
    public Guid AtractivoId { get; set; }
    public string NombreAtractivo { get; set; } = string.Empty;
    public string NombreAutor { get; set; } = string.Empty;
    public string? PaisOrigen { get; set; }
    public int Puntuacion { get; set; }
    public string Comentario { get; set; } = string.Empty;
    public string Idioma { get; set; } = "es";
    public bool EsAprobada { get; set; }
    public DateTime FechaResena { get; set; }
}
