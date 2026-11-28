namespace Samaipata.Application.DTOs;

public class AtractivoResponseDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? DescripcionLarga { get; set; }
    public int? AltitudMetros { get; set; }
    public int? TiempoVisitaMinutos { get; set; }
    public string? Dificultad { get; set; }
    public string? MejorEpoca { get; set; }
    public decimal? PrecioAproximado { get; set; }
    public string? RangoPrecio { get; set; }
    public string Moneda { get; set; } = "BOB";
    public string? HorarioApertura { get; set; }
    public string? HorarioCierre { get; set; }
    public string? DiasAbiertoJson { get; set; }
    public bool RequiereGuia { get; set; }
    public string? EquipamientoRecomendado { get; set; }
    public bool RequiereReserva { get; set; }
    public string? TelefonoEmergencia { get; set; }
    public string? Acceso { get; set; }
    public bool EsPatrimonio { get; set; }
    public int VisitasCount { get; set; }
    public bool EsDestacado { get; set; }
    public string? Direccion { get; set; }
    public string? WhatsApp { get; set; }
    public bool EsActivo { get; set; }
    public int? Puntuacion { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public int? OrdenDisplay { get; set; }
    public string PilarSostenibilidad { get; set; } = "Ninguno";
    public string Estado { get; set; } = "Abierto";
    public string? MotivoCierre { get; set; }
    public DateTime? UltimaActualizacionEstado { get; set; }
    public string? ActualizadoPorEstado { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public UbicacionDto? Ubicacion { get; set; }
    public CategoriaDto? Categoria { get; set; }
    public List<EtiquetaDto> Etiquetas { get; set; } = new();
    public List<AtractivoImagenDto> Imagenes { get; set; } = new();
}

public class UbicacionDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? Direccion { get; set; }
}

public class CategoriaDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Icono { get; set; }
    public string? Color { get; set; }
    public int? OrdenDisplay { get; set; }
    public bool EsActiva { get; set; }
}

public class EtiquetaDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}

public class AtractivoImagenDto
{
    public Guid Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? UrlThumbnail { get; set; }
    public string? Descripcion { get; set; }
    public string? PublicId { get; set; }
    public bool EsPrincipal { get; set; }
    public int? Orden { get; set; }
}
