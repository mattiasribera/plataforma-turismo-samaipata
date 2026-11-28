using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

/// <summary>Dashboard statistics (GET /api/dashboard/stats and /api/admin/stats).</summary>
public record GetDashboardStatsQuery : IRequest<DashboardStatsDto>;

/// <summary>Interaction heatmap GeoJSON (GET /api/admin/estadisticas/heatmap).</summary>
public record GetDashboardHeatmapQuery : IRequest<object>;
