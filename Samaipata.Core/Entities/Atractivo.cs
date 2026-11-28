namespace Samaipata.Core.Entities;

public class Atractivo : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? UbicacionId { get; set; }
    public Ubicacion? Ubicacion { get; set; }

    public Guid? CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public string? DescripcionLarga { get; set; }

    public string? Dificultad { get; set; }

    public string? MejorEpoca { get; set; }

    public decimal? PrecioAproximado { get; set; }

    public TimeSpan? HorarioApertura { get; set; }
    public TimeSpan? HorarioCierre { get; set; }

    public string? DiasAbiertoJson { get; set; }

    public string? EquipamientoRecomendado { get; set; }

    public string? TelefonoEmergencia { get; set; }

    public string? Acceso { get; set; }

    public bool EsPatrimonio { get; set; } = false;

    public string? SeoTitle { get; set; }

    public string? SeoDescription { get; set; }

    public string? SeoKeywords { get; set; }

    public bool EsDestacado { get; set; } = false;

    public string? Direccion { get; set; }

    public string? WhatsApp { get; set; }

    public bool EsActivo { get; set; } = true;
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }

    public string? NotaCierre { get; set; }

    public ICollection<AtractivoEtiqueta> AtractivoEtiquetas { get; set; } = new List<AtractivoEtiqueta>();
    public ICollection<AtractivoImagen> Imagenes { get; set; } = new List<AtractivoImagen>();
    public ICollection<Resena> Resenas { get; set; } = new List<Resena>();
}
