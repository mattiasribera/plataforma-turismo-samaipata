using FluentAssertions;
using Moq;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Application.Handlers;
using Samaipata.Application.Interfaces;

namespace Samaipata.Tests;

/// <summary>The dashboard handlers return the read model from the port unchanged.</summary>
public class DashboardHandlersTests
{
    private readonly Mock<IDashboardReadService> _reader = new();

    [Fact]
    public async Task GetStats_ReturnsReadModel()
    {
        var stats = new DashboardStatsDto { TotalAtractivos = 7, InteresDestacado = "X" };
        _reader.Setup(r => r.GetStatsAsync()).ReturnsAsync(stats);

        var result = await new GetDashboardStatsQueryHandler(_reader.Object).Handle(new GetDashboardStatsQuery(), CancellationToken.None);

        result.Should().BeSameAs(stats);
    }

    [Fact]
    public async Task GetHeatmap_ReturnsReadModel()
    {
        var heatmap = new { type = "FeatureCollection" };
        _reader.Setup(r => r.GetHeatmapAsync()).ReturnsAsync(heatmap);

        var result = await new GetDashboardHeatmapQueryHandler(_reader.Object).Handle(new GetDashboardHeatmapQuery(), CancellationToken.None);

        result.Should().BeSameAs(heatmap);
    }
}
