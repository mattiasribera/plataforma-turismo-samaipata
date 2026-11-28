using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.API.DTOs;
using Samaipata.Application.Interfaces;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/scraper")]
public class ScraperController : ControllerBase
{
    private readonly IGoogleMapsScraperService _scraper;

    public ScraperController(IGoogleMapsScraperService scraper)
    {
        _scraper = scraper;
    }

    [HttpPost("google-maps")]
    [Authorize(Policy = "EditorOrAbove")]
    public async Task<IActionResult> ScrapeGoogleMaps([FromBody] GoogleMapsScraperDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Url))
            return BadRequest(new { message = "La URL es requerida." });

        var result = await _scraper.ScrapeAsync(dto.Url.Trim());

        if (!result.IsSuccess)
            return BadRequest(new { message = result.ErrorMessage });

        return Ok(new GoogleMapsScraperResultDto
        {
            Nombre = result.Nombre ?? "Sin nombre",
            Latitud = result.Latitud,
            Longitud = result.Longitud
        });
    }
}
