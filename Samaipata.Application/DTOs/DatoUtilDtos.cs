namespace Samaipata.Application.DTOs;

/// <summary>A useful data entry as returned by /api/DatosUtiles.</summary>
public class DatoUtilReadDto
{
    public Guid Id { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? Valor { get; set; }
    public string? Icono { get; set; }
    public string? Telefono { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public int OrdenDisplay { get; set; }
    public bool EsActivo { get; set; }
    public bool EsEmergencia { get; set; }
}

/// <summary>
/// DTO específico para contactos de emergencia con información geográfica.
/// Optimizado para consumo offline en modo emergencia.
/// </summary>
public class ContactoEmergenciaDto
{
    public Guid Id { get; set; }
    public string Categoria { get; set; } = string.Empty;  // Hospital, Policia, Farmacia, Otros
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string Telefono { get; set; } = string.Empty;
    public string? Icono { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? Direccion { get; set; }
    public int OrdenDisplay { get; set; }
}

/// <summary>
/// Agrupación de contactos de emergencia por categoría.
/// </summary>
public class EmergenciaResponseDto
{
    public List<ContactoEmergenciaDto> Hospitales { get; set; } = new();
    public List<ContactoEmergenciaDto> Policia { get; set; } = new();
    public List<ContactoEmergenciaDto> Farmacias { get; set; } = new();
    public List<ContactoEmergenciaDto> Otros { get; set; } = new();
    public DateTime LastUpdated { get; set; }
}
