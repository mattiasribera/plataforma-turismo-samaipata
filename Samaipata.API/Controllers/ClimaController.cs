using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Samaipata.Application.Interfaces;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/clima")]
[AllowAnonymous]
public class ClimaController : ControllerBase
{
    private readonly IClimaService _climaService;
    private readonly ILogger<ClimaController> _logger;

    public ClimaController(IClimaService climaService, ILogger<ClimaController> logger)
    {
        _climaService = climaService;
        _logger = logger;
    }

    /// GET /api/clima/samaipata — Clima actual en Samaipata
    [HttpGet("samaipata")]
    public async Task<IActionResult> GetClimaSamaipata()
    {
        var clima = await _climaService.GetClimaSamaipataAsync();
        return Ok(clima);
    }

    /// GET /api/clima/extendido — Clima actual + pronóstico 3 días (Open-Meteo, gratis)
    [HttpGet("extendido")]
    public async Task<IActionResult> GetClimaExtendido()
    {
        var clima = await _climaService.GetClimaExtendidoAsync();
        return Ok(clima);
    }
}
