namespace Samaipata.Application.DTOs;

public class ResenaResponseDto
{
    public Guid Id { get; set; }
    public Guid AtractivoId { get; set; }
    public string NombreAutor { get; set; } = string.Empty;
    public string? PaisOrigen { get; set; }
    public int Puntuacion { get; set; }
    public string Comentario { get; set; } = string.Empty;
    public string Idioma { get; set; } = "es";
    public DateTime FechaResena { get; set; }
}
