using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Samaipata.API.DTOs;
using Samaipata.Application.Commands;


namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/offline")]
[AllowAnonymous]
public class OfflineController : ControllerBase
{
    private readonly ISender _sender;

    public OfflineController(ISender sender) => _sender = sender;

    /// GET /api/offline/bundle/{zona} — Bundle de datos para uso offline
    [HttpGet("bundle/{zona}")]
    public async Task<IActionResult> GetBundle(string zona)
    {
        var bundle = await _sender.Send(new GetOfflineBundleQuery(zona));

        // Global alerts (no zonaAfectada) are part of every zone, so on their own they do not make a zone exist.
        var esTodas = string.Equals(zona, "todas", StringComparison.OrdinalIgnoreCase);
        var tieneAlertasDeZona = bundle.Alertas.Any(a => esTodas || !string.IsNullOrEmpty(a.ZonaAfectada));

        if (bundle.Atractivos.Count == 0 && bundle.Servicios.Count == 0 && !tieneAlertasDeZona)
        {
            return NotFound(new ApiError
            {
                Code = "NOT_FOUND",
                Message = $"No se encontraron datos para la zona '{zona}'."
            });
        }

        return Ok(bundle);
    }
}
