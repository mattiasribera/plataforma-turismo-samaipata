using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FluentAssertions;

namespace Samaipata.Tests;

/// <summary>
/// One RN7 segment read from the golden copy: coordinates are [lng, lat] exactly as stored.
/// </summary>
public sealed record GoldenRoadSegment(string ZonaId, string Label, int Orden, IReadOnlyList<(double Lng, double Lat)> Coordinates);

/// <summary>
/// Loads <c>data/road/rn7-segments.geojson</c>, the golden copy of the exact RN7 road drawing.
/// </summary>
public static class GoldenRoadFile
{
    /// <summary>Repository-relative path of the golden copy.</summary>
    public const string RelativePath = "data/road/rn7-segments.geojson";

    /// <summary>Finds the repository root by walking up from the test binaries to the solution file.</summary>
    public static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Samaipata.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Samaipata.sln not found above " + AppContext.BaseDirectory);
    }

    /// <summary>Reads the golden segments in file order.</summary>
    public static IReadOnlyList<GoldenRoadSegment> Load()
    {
        var path = Path.Combine(FindRepositoryRoot(), RelativePath);
        using var doc = JsonDocument.Parse(File.ReadAllText(path));

        return doc.RootElement.GetProperty("features").EnumerateArray().Select(feature =>
        {
            var props = feature.GetProperty("properties");
            var coords = feature.GetProperty("geometry").GetProperty("coordinates").EnumerateArray()
                .Select(p => (p[0].GetDouble(), p[1].GetDouble()))
                .ToList();
            return new GoldenRoadSegment(
                props.GetProperty("zonaId").GetString()!,
                props.GetProperty("label").GetString()!,
                props.GetProperty("orden").GetInt32(),
                coords);
        }).ToList();
    }

    /// <summary>
    /// SHA-256 over a canonical serialization: per segment its zonaId line, then one line per point with the
    /// IEEE-754 bit patterns of lng and lat in hex. Any change to any coordinate bit changes the hash.
    /// </summary>
    public static string CanonicalSha256(IEnumerable<GoldenRoadSegment> segments)
    {
        var sb = new StringBuilder();
        foreach (var segment in segments)
        {
            sb.Append(segment.ZonaId).Append('\n');
            foreach (var (lng, lat) in segment.Coordinates)
            {
                sb.Append(BitConverter.DoubleToInt64Bits(lng).ToString("x16"))
                  .Append(' ')
                  .Append(BitConverter.DoubleToInt64Bits(lat).ToString("x16"))
                  .Append('\n');
            }
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()))).ToLowerInvariant();
    }
}

/// <summary>
/// Guards the golden copy of the RN7 geometry: any accidental edit of the file fails CI.
/// </summary>
public class GoldenRoadGeometryTests
{
    /// <summary>SHA-256 recorded when the golden copy was exported from the dev DB (2026-10-12).</summary>
    private const string ExpectedSha256 = "7585bef3f400afa4edb822857b56af8316849816e56fecc2bf075a61b664c4f9";

    [Fact]
    public void GoldenCopy_HasTheSixSegmentsWithTheirExactPointCounts()
    {
        var segments = GoldenRoadFile.Load();

        segments.Select(s => (s.ZonaId, s.Orden, s.Coordinates.Count)).Should().Equal(
            ("cuevas-samaipata", 1, 149),
            ("bermejo-cuevas", 2, 194),
            ("angostura-bermejo", 3, 116),
            ("el-torno-angostura", 4, 187),
            ("la-guardia-el-torno", 5, 133),
            ("sc-la-guardia", 6, 272));
        segments.Sum(s => s.Coordinates.Count).Should().Be(1051);
    }

    [Fact]
    public void GoldenCopy_CoordinatesMatchTheRecordedHash()
    {
        GoldenRoadFile.CanonicalSha256(GoldenRoadFile.Load()).Should().Be(ExpectedSha256);
    }

    [Fact]
    public void GoldenCopy_CoordinatesAreLngLatInsideBolivia()
    {
        foreach (var segment in GoldenRoadFile.Load())
        {
            segment.Coordinates.Should().OnlyContain(c => c.Lng < -63 && c.Lng > -64 && c.Lat < -17 && c.Lat > -19,
                $"segment {segment.ZonaId} must be [lng, lat] around Samaipata");
        }
    }
}
