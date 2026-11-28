namespace Samaipata.Core.Entities;

public enum EstadoNoticia
{
    Borrador,
    Publicado
}

public class Noticia : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Titulo { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Resumen { get; set; }
    public string ContenidoHtml { get; set; } = string.Empty;
    public DateTime? FechaEvento { get; set; }
    public EstadoNoticia Estado { get; set; } = EstadoNoticia.Borrador;
    public string? ImagenPrincipalPublicId { get; set; }
    public string? ImagenPrincipalUrl { get; set; }
}
