namespace Samaipata.Core.Entities;

public class Traduccion
{
    public int Id { get; set; }
    public string TablaRelacionada { get; set; } = string.Empty;
    public Guid RegistroId { get; set; }
    public string Campo { get; set; } = string.Empty;
    public string Idioma { get; set; } = string.Empty; // "es", "en", "pt"
    public string Valor { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}