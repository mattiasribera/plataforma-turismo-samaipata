namespace Samaipata.Application.DTOs;

public class CategoriaReadDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Tipo { get; set; }
    public string? Icono { get; set; }
    public string? Color { get; set; }
    public int OrdenDisplay { get; set; }
    public bool EsActiva { get; set; }
}
