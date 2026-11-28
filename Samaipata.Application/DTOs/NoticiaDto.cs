namespace Samaipata.Application.DTOs;

public class NoticiaDto
{
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Resumen { get; set; }
    public string ContenidoHtml { get; set; } = string.Empty;
    public DateTime? FechaEvento { get; set; }
    public string Estado { get; set; } = "Borrador";
    public string? ImagenPrincipalPublicId { get; set; }
    public string? ImagenPrincipalUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class NoticiaResumenDto
{
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Resumen { get; set; }
    public DateTime? FechaEvento { get; set; }
    public string Estado { get; set; } = "Borrador";
    public string? ImagenPrincipalUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
