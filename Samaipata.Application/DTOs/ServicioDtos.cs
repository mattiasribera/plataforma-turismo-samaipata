namespace Samaipata.Application.DTOs;

// JSON contract of the Servicios endpoints (/api/servicios) and of the servicios in the offline bundle
// (/api/offline/bundle/{zona}). Both serialize the same properties in the same order; they differ only in how
// the handlers fill them (the Servicios endpoints apply display fallbacks, the bundle does not).

/// <summary>Servicio read model.</summary>
public class ServicioReadDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? Subcategoria { get; set; }
    public Guid? UbicacionId { get; set; }
    public Guid? CategoriaId { get; set; }
    public List<ImagenReadDto> Imagenes { get; set; } = new();

    // Slim DTOs instead of EF entities to avoid cycles and over-exposure.
    public UbicacionSlimDto? Ubicacion { get; set; }
    public CategoriaSlimDto? Categoria { get; set; }

    // Flattened category name for the frontend.
    public string? CategoriaNombre => Categoria?.Nombre;

    public decimal? PrecioDesde { get; set; }
    public decimal? PrecioHasta { get; set; }
    public string? HorarioAtencion { get; set; }
    public bool EsActivo { get; set; } = true;

    public string? Direccion { get; set; }
    public string? WhatsApp { get; set; }
    public string? Telefono { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public bool EsDestacado { get; set; }
}

/// <summary>Image of a servicio or atractivo (read side).</summary>
public class ImagenReadDto
{
    public Guid Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? PublicId { get; set; }
    public int Orden { get; set; }
    public bool EsPrincipal { get; set; }
}

public class UbicacionSlimDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? Direccion { get; set; }
}

public class CategoriaSlimDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}
