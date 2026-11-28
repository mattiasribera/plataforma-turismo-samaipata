using Samaipata.Application.DTOs;

namespace Samaipata.Application.Interfaces;

/// <summary>Read port for the admin dashboard aggregates (counters, rankings, telemetry, heatmap).</summary>
public interface IDashboardReadService
{
    /// <summary>Dashboard statistics.</summary>
    Task<DashboardStatsDto> GetStatsAsync();

    /// <summary>Interaction heatmap as a GeoJSON FeatureCollection (anonymous object serialized as is).</summary>
    Task<object> GetHeatmapAsync();
}
