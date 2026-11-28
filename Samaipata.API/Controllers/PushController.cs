using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samaipata.Application.Interfaces;
using Samaipata.Application.Commands;

namespace Samaipata.API.Controllers;

public class PushSubscribeDto
{
    public string Endpoint { get; set; } = string.Empty;
    public PushSubscriptionKeys Keys { get; set; } = new();
    public string? ZonaPreferida { get; set; }
}

public class PushSubscriptionKeys
{
    public string P256DH { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
}

[ApiController]
[Route("api/push")]
public class PushController : ControllerBase
{
    private readonly IMediator _mediator;

    public PushController(IMediator mediator) => _mediator = mediator;

    [HttpPost("subscribe")]
    [AllowAnonymous]
    public async Task<IActionResult> Subscribe([FromBody] PushSubscribeDto dto)
    {
        if (string.IsNullOrEmpty(dto.Endpoint) ||
            string.IsNullOrEmpty(dto.Keys.P256DH) ||
            string.IsNullOrEmpty(dto.Keys.Auth))
        {
            return BadRequest(new { message = "Faltan campos requeridos: endpoint, keys.p256dh, keys.auth" });
        }

        await _mediator.Send(new SubscribePushCommand(dto.Endpoint, dto.Keys.P256DH, dto.Keys.Auth, dto.ZonaPreferida));
        return Ok(new { message = "Suscripción registrada" });
    }

    [HttpPost("unsubscribe")]
    [AllowAnonymous]
    public async Task<IActionResult> Unsubscribe([FromBody] Dictionary<string, string> body)
    {
        if (!body.TryGetValue("endpoint", out var endpoint) || string.IsNullOrEmpty(endpoint))
            return BadRequest(new { message = "Falta el campo 'endpoint'" });

        await _mediator.Send(new UnsubscribePushCommand(endpoint));
        return Ok(new { message = "Suscripción desactivada" });
    }

    [HttpPost("test")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> SendTest([FromServices] IPushNotificationService pushService)
    {
        var enviados = await pushService.SendTestNotificationAsync();
        return Ok(new { message = $"Notificación de prueba enviada a {enviados} suscriptores" });
    }

    [HttpGet("stats")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> GetStats()
    {
        var stats = await _mediator.Send(new GetPushStatsQuery());
        return Ok(new { stats.Total, stats.Activos, stats.Fallidos, ultimosLogs = stats.UltimosLogs });
    }
}
