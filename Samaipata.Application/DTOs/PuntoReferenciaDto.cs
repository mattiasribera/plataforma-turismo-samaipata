namespace Samaipata.Application.DTOs;

public class PuntoReferenciaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string? Tramo { get; set; }
    public string? Ruta { get; set; }
    public bool Vigente { get; set; }
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
    public string? FotoUrl { get; set; }
}
