namespace Samaipata.Core.Entities;

public class Etiqueta : BaseEntity
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;

    public ICollection<AtractivoEtiqueta>? AtractivoEtiquetas { get; set; }
}

/// <summary>
/// Entidad intermedia para relación muchos-a-muchos
/// </summary>
public class AtractivoEtiqueta : BaseEntity
{
    public Guid AtractivoId { get; set; }
    public Atractivo? Atractivo { get; set; }

    public int EtiquetaId { get; set; }
    public Etiqueta? Etiqueta { get; set; }
}
