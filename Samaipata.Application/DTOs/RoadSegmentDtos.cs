namespace Samaipata.Application.DTOs;

/// <summary>
/// Road segment as returned by <c>GET api/v1/ruta-rn7</c>. Keeps the legacy RutaTramo shape
/// (<c>coordenadasJson</c> as <c>[[lat, lng], ...]</c> text) and adds <see cref="Version"/>.
/// </summary>
public class RoadSegmentReadDto
{
    /// <summary>Legacy identifier; now equal to <see cref="ZonaId"/> (the stable key).</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Stable segment key.</summary>
    public string ZonaId { get; set; } = string.Empty;

    /// <summary>Segment name.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Order along the route.</summary>
    public int Orden { get; set; }

    /// <summary>Geometry as <c>[[lat, lng], ...]</c> JSON text, exact round-trip doubles.</summary>
    public string CoordenadasJson { get; set; } = "[]";

    /// <summary>Current version; send it back in <c>PUT {zonaId}</c>.</summary>
    public int Version { get; set; }

    /// <summary>When the segment was created.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>When the segment was last changed.</summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Who last changed the segment.</summary>
    public string? UpdatedBy { get; set; }
}

/// <summary>One entry of <c>GET api/v1/ruta-rn7/{zonaId}/revisions</c>.</summary>
public class RoadSegmentRevisionDto
{
    /// <summary>Segment version captured by the revision.</summary>
    public int Version { get; set; }

    /// <summary>Label at that version.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Order at that version.</summary>
    public int Orden { get; set; }

    /// <summary>Number of points of the geometry at that version.</summary>
    public int PointCount { get; set; }

    /// <summary>When the revision was written.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Who wrote the revision.</summary>
    public string? CreatedBy { get; set; }
}
