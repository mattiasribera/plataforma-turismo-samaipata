namespace Samaipata.Application.DTOs;

public class CreateAtractivoDto
{
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? DescripcionLarga { get; set; }
    public List<ImagenDto>? Imagenes { get; set; }
    public Guid? UbicacionId { get; set; }
    public Guid? CategoriaId { get; set; }
    public int? TiempoVisitaMinutos { get; set; }
    public int? AltitudMetros { get; set; }
    public decimal? PrecioAproximado { get; set; }
    public string? RangoPrecio { get; set; }
    public string? Dificultad { get; set; }
    public string? MejorEpoca { get; set; }
    public bool RequiereGuia { get; set; } = false;
    public bool EsDestacado { get; set; } = false;
    public bool EsActivo { get; set; } = true;
    public int? Puntuacion { get; set; }
    public string? WhatsApp { get; set; }
    public string? Direccion { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public int PilarSostenibilidad { get; set; } = 0;
    public bool EsPatrimonio { get; set; } = false;
    public List<int>? EtiquetaIds { get; set; }
}

public class UpdateAtractivoDto
{
    public string? Nombre { get; set; }
    public string? Slug { get; set; }
    public string? Descripcion { get; set; }
    public string? DescripcionLarga { get; set; }
    public List<ImagenDto>? Imagenes { get; set; }
    public Guid? UbicacionId { get; set; }
    public Guid? CategoriaId { get; set; }
    public int? TiempoVisitaMinutos { get; set; }
    public int? AltitudMetros { get; set; }
    public decimal? PrecioAproximado { get; set; }
    public string? RangoPrecio { get; set; }
    public string? Dificultad { get; set; }
    public string? MejorEpoca { get; set; }
    public bool? RequiereGuia { get; set; }
    public bool? EsDestacado { get; set; }
    public bool? EsActivo { get; set; }
    public int? Puntuacion { get; set; }
    public string? WhatsApp { get; set; }
    public string? Direccion { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public int? PilarSostenibilidad { get; set; }
    public bool? EsPatrimonio { get; set; }
    public List<int>? EtiquetaIds { get; set; }
}

public class ImagenDto
{
    public string Url { get; set; } = string.Empty;
    public string? UrlThumbnail { get; set; }
    public string? Descripcion { get; set; }
    public string? PublicId { get; set; }
    public bool EsPrincipal { get; set; }
    public int? Orden { get; set; }
}

public class AtractivoQueryParametersDto
{
    public string? Search { get; set; }
    public string? Categoria { get; set; }
    public Guid? UbicacionId { get; set; }
    public bool? EsDestacado { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SortBy { get; set; }
    public bool SortDescending { get; set; } = false;
}
