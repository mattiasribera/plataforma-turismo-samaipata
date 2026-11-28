using NetTopologySuite.Geometries;

namespace Samaipata.Core.Entities;

public enum TipoPuntoReferencia
{
    Reten = 1,
    Gasolinera = 2,
    Peaje = 3
}

public class PuntoReferenciaAbc
{
    public int Id { get; set; }

    public int AbcId { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public TipoPuntoReferencia Tipo { get; set; }

    public string? Tramo { get; set; }

    public string? Ruta { get; set; }

    public bool Vigente { get; set; } = true;

    public decimal Latitud { get; set; }

    public decimal Longitud { get; set; }

    public string? FotoUrl { get; set; }

    public DateTime UltimaSincronizacion { get; set; } = DateTime.UtcNow;

    /// <summary>Ubicación espacial (PostGIS Point) para consultas geográficas.</summary>
    public Point? Ubicacion { get; set; }
}
