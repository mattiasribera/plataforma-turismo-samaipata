namespace Samaipata.Core.Entities;

public class ServicioImagen : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ServicioId { get; set; }
    
    public Servicio? Servicio { get; set; }

    public string Url { get; set; } = string.Empty;

    public string? PublicId { get; set; }

    public string? Alt { get; set; }

    public int Orden { get; set; } = 0;

    public bool EsPrincipal { get; set; } = false;
}
