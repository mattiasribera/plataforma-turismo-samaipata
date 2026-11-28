namespace Samaipata.Core.Entities;

public class AtractivoImagen : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AtractivoId { get; set; }
    
    public Atractivo? Atractivo { get; set; }

    public string Url { get; set; } = string.Empty;

    public string? PublicId { get; set; }

    public string? UrlThumbnail { get; set; }

    public string? Alt { get; set; }

    public int Orden { get; set; } = 0;

    public bool EsPrincipal { get; set; } = false;
}
