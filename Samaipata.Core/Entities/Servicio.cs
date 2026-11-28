namespace Samaipata.Core.Entities;

public class Servicio : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? UbicacionId { get; set; }
    public Ubicacion? Ubicacion { get; set; }

    public Guid? CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    public string? Subcategoria { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public decimal? PrecioDesde { get; set; }

    public decimal? PrecioHasta { get; set; }

    public string? HorarioAtencion { get; set; }

    public string? Direccion { get; set; }

    public string? WhatsApp { get; set; }

    public string? Telefono { get; set; }

    public bool EsDestacado { get; set; } = false;

    public bool EsActivo { get; set; } = true;
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }

    public ICollection<ServicioImagen> Imagenes { get; set; } = new List<ServicioImagen>();
}
