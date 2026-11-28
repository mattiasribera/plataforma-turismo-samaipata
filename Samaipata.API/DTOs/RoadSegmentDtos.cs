namespace Samaipata.API.DTOs;

/// <summary>Body of <c>PUT api/v1/ruta-rn7/{zonaId}</c>.</summary>
public class RoadSegmentUpsertDto
{
    /// <summary>Segment name.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Order along the route.</summary>
    public int Orden { get; set; }

    /// <summary>Geometry as <c>[[lat, lng], ...]</c>; at least 2 points.</summary>
    public List<double[]>? Coordenadas { get; set; }

    /// <summary>Version the client last read; 0 to create a new segment.</summary>
    public int Version { get; set; }
}

/// <summary>Item of the legacy bulk <c>PUT api/v1/ruta-rn7</c> body (order = array position).</summary>
public class RutaTramoUpdateDto
{
    /// <summary>Stable segment key.</summary>
    public string ZonaId { get; set; } = string.Empty;

    /// <summary>Segment name.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Geometry as <c>[[lat, lng], ...]</c> JSON text.</summary>
    public string CoordenadasJson { get; set; } = "[]";
}
