namespace Samaipata.Application.DTOs;

public class GeoJsonFeatureCollection
{
    public string Type { get; set; } = "FeatureCollection";
    public List<GeoJsonFeature> Features { get; set; } = new();
}

public class GeoJsonFeature
{
    public string Type { get; set; } = "Feature";
    public GeoJsonGeometry Geometry { get; set; } = new();
    public GeoJsonProperties Properties { get; set; } = new();
}

public class GeoJsonGeometry
{
    public string Type { get; set; } = "Point";
    public double[] Coordinates { get; set; } = Array.Empty<double>();
}

public class GeoJsonProperties
{
    public int Id { get; set; }
    public string Ruta { get; set; } = string.Empty;
    public string Tramo { get; set; } = string.Empty;
    public string Zona { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public int NivelAlerta { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string Evento { get; set; } = string.Empty;
    public string Clima { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? HorarioCorte { get; set; }
    public string? Desvio { get; set; }
    public string? FotoUrl { get; set; }
    public DateTime FechaIncidente { get; set; }
    public DateTime FechaActualizacion { get; set; }
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
}
