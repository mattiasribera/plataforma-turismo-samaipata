using NetTopologySuite.Geometries;

namespace Samaipata.Core.Entities;

public class DatoUtil : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Categoria { get; set; } = string.Empty;

    public string Titulo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public string? Valor { get; set; }

    public string? Icono { get; set; }

    public string? Telefono { get; set; }

    public double? Latitud { get; set; }

    public double? Longitud { get; set; }

    public int OrdenDisplay { get; set; } = 0;

    public bool EsActivo { get; set; } = true;

    public bool EsEmergencia { get; set; } = false;

    /// <summary>Ubicación espacial (PostGIS Point) para consultas geográficas.</summary>
    public Point? Ubicacion { get; set; }
}
