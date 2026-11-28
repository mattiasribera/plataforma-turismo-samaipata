using NetTopologySuite.Geometries;

namespace Samaipata.Core.Entities;

/// <summary>
/// Append-only history of a <see cref="RoadSegment"/>: one row per version, never updated or deleted.
/// </summary>
public class RoadSegmentRevision
{
    /// <summary>Surrogate key.</summary>
    public long Id { get; set; }

    /// <summary>Segment this revision belongs to.</summary>
    public string ZonaId { get; set; } = string.Empty;

    /// <summary>Segment version captured by this revision.</summary>
    public int Version { get; set; }

    /// <summary>Geometry at this version.</summary>
    public LineString Geom { get; set; } = null!;

    /// <summary>Label at this version.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Order at this version.</summary>
    public int Orden { get; set; }

    /// <summary>When this revision was written.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Who wrote this revision.</summary>
    public string? CreatedBy { get; set; }
}
