using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Interfaces;

namespace Samaipata.Application.Handlers;

/// <summary>The dashboard is a read model: the aggregates are projected in SQL by <see cref="IDashboardReadService"/>.</summary>
public class GetDashboardStatsQueryHandler : IRequestHandler<GetDashboardStatsQuery, DashboardStatsDto>
{
    private readonly IDashboardReadService _reader;

    public GetDashboardStatsQueryHandler(IDashboardReadService reader) => _reader = reader;

    public Task<DashboardStatsDto> Handle(GetDashboardStatsQuery request, CancellationToken cancellationToken)
        => _reader.GetStatsAsync();
}

public class GetDashboardHeatmapQueryHandler : IRequestHandler<GetDashboardHeatmapQuery, object>
{
    private readonly IDashboardReadService _reader;

    public GetDashboardHeatmapQueryHandler(IDashboardReadService reader) => _reader = reader;

    public Task<object> Handle(GetDashboardHeatmapQuery request, CancellationToken cancellationToken)
        => _reader.GetHeatmapAsync();
}
