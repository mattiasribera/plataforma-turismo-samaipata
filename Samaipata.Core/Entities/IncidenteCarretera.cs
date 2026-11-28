using NetTopologySuite.Geometries;

namespace Samaipata.Core.Entities;

public class IncidenteCarretera
{
    public int Id { get; set; }

    public string Ruta { get; set; } = "0007";
    public string Tramo { get; set; } = string.Empty;
    public string Zona { get; set; } = string.Empty;

    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
    
    public string Sector { get; set; } = string.Empty;
    public string ProgInicio { get; set; } = string.Empty;
    
    public int NivelAlerta { get; set; } = 1;
    public string Estado { get; set; } = string.Empty;
    public string Evento { get; set; } = string.Empty;
    public string Clima { get; set; } = string.Empty;
    
    public string? HorarioCorte { get; set; }
    public string? Desvio { get; set; }
    public string? Descripcion { get; set; }
    public string? FotoUrl { get; set; }
    
    public DateTime FechaIncidente { get; set; }
    public DateTime FechaActualizacion { get; set; }
    public string Fuente { get; set; } = "ABC-Sync";
    public bool IsManual { get; set; } = false;
    public string? CreadoPor { get; set; }
    
    public int IdRegistroAbc { get; set; }

    /// <summary>Ubicación espacial (PostGIS Point) para consultas geográficas.</summary>
    public Point? Ubicacion { get; set; }
}
