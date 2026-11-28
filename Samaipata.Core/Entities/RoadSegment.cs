using System.Globalization;
using System.Text;
using System.Text.Json;
using NetTopologySuite.Geometries;

namespace Samaipata.Core.Entities;

/// <summary>
/// One drawn segment of the RN7 road, stored as a PostGIS LineString (SRID 4326, x = lng, y = lat).
/// The geometry is the exact road drawing: it is only ever replaced through a versioned upsert that
/// also appends a <see cref="RoadSegmentRevision"/>.
/// </summary>
public class RoadSegment
{
    /// <summary>WGS 84.</summary>
    public const int Srid = 4326;

    /// <summary>Maximum length of <see cref="ZonaId"/>.</summary>
    public const int ZonaIdMaxLength = 64;

    /// <summary>Maximum length of <see cref="Label"/>.</summary>
    public const int LabelMaxLength = 200;

    /// <summary>Stable key of the segment (e.g. <c>cuevas-samaipata</c>).</summary>
    public string ZonaId { get; set; } = string.Empty;

    /// <summary>Human readable name (e.g. "Las Cuevas → Samaipata").</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Display order along the route.</summary>
    public int Orden { get; set; }

    /// <summary>Road geometry, x = longitude, y = latitude.</summary>
    public LineString Geom { get; set; } = null!;

    /// <summary>Optimistic concurrency version; incremented on every change.</summary>
    public int Version { get; set; }

    /// <summary>When the segment was first created (copied from the legacy row on migration).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>When the segment was last changed; null if never changed since creation.</summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Who last changed the segment.</summary>
    public string? UpdatedBy { get; set; }

    /// <summary>
    /// Validates <paramref name="latLng"/> (<c>[[lat, lng], ...]</c>) and builds the LineString without
    /// altering any value: every double is copied as-is (x = lng, y = lat), in order.
    /// </summary>
    /// <returns>The error message, or null when <paramref name="geometry"/> was created.</returns>
    public static string? TryCreateGeometry(IReadOnlyList<IReadOnlyList<double>>? latLng, out LineString? geometry)
    {
        geometry = null;
        if (latLng == null || latLng.Count < 2)
            return "A segment needs at least 2 points.";

        var coordinates = new Coordinate[latLng.Count];
        for (var i = 0; i < latLng.Count; i++)
        {
            var point = latLng[i];
            if (point == null || point.Count != 2)
                return $"Point {i} must be [lat, lng].";

            double lat = point[0], lng = point[1];
            if (!double.IsFinite(lat) || lat < -90 || lat > 90)
                return $"Point {i} has an invalid latitude.";
            if (!double.IsFinite(lng) || lng < -180 || lng > 180)
                return $"Point {i} has an invalid longitude.";

            coordinates[i] = new Coordinate(lng, lat);
        }

        geometry = new LineString(coordinates) { SRID = Srid };
        return null;
    }

    /// <summary>
    /// Parses legacy <c>CoordenadasJson</c> text (<c>[[lat, lng], ...]</c>) and builds the LineString.
    /// </summary>
    /// <returns>The error message, or null when <paramref name="geometry"/> was created.</returns>
    public static string? TryCreateGeometryFromJson(string? coordenadasJson, out LineString? geometry)
    {
        geometry = null;
        if (string.IsNullOrWhiteSpace(coordenadasJson))
            return "Coordinates are required.";

        List<double[]>? points;
        try
        {
            points = JsonSerializer.Deserialize<List<double[]>>(coordenadasJson);
        }
        catch (JsonException)
        {
            return "Coordinates must be a JSON array of [lat, lng] pairs.";
        }

        return TryCreateGeometry(points?.Select(p => (IReadOnlyList<double>)p).ToList(), out geometry);
    }

    /// <summary>Returns the geometry as <c>[[lat, lng], ...]</c> pairs.</summary>
    public static double[][] ToLatLng(LineString geometry) =>
        geometry.Coordinates.Select(c => new[] { c.Y, c.X }).ToArray();

    /// <summary>
    /// Serializes the geometry in the legacy <c>CoordenadasJson</c> text format: <c>[[lat, lng], [lat, lng]]</c>
    /// with shortest round-trip doubles, so parsing it back yields the same bits.
    /// </summary>
    public static string ToLatLngJson(LineString geometry)
    {
        var sb = new StringBuilder("[");
        var coordinates = geometry.Coordinates;
        for (var i = 0; i < coordinates.Length; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append('[')
              .Append(coordinates[i].Y.ToString("R", CultureInfo.InvariantCulture))
              .Append(", ")
              .Append(coordinates[i].X.ToString("R", CultureInfo.InvariantCulture))
              .Append(']');
        }

        return sb.Append(']').ToString();
    }
}
