using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "SuperAdminOnly")]
public class AdminController : ControllerBase
{
    private readonly ISender _sender;

    public AdminController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("stats")]
    public async Task<ActionResult<DashboardStatsDto>> GetStats()
    {
        return Ok(await _sender.Send(new GetDashboardStatsQuery()));
    }

    [HttpGet("estadisticas/heatmap")]
    public async Task<IActionResult> GetHeatmap()
    {
        return Ok(await _sender.Send(new GetDashboardHeatmapQuery()));
    }
}
