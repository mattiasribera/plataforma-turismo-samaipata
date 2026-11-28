namespace Samaipata.API.DTOs;

public class AddNoticiaDto
{
    public string Titulo { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? Resumen { get; set; }
    public string ContenidoHtml { get; set; } = string.Empty;
    public DateTime? FechaEvento { get; set; }
    public string? Estado { get; set; }
    public string? ImagenPrincipalPublicId { get; set; }
    public string? ImagenPrincipalUrl { get; set; }
}
