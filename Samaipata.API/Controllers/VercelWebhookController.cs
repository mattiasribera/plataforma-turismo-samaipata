using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/v1/health/webhooks")]
[AllowAnonymous]
public class VercelWebhookController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<VercelWebhookController> _logger;

    public VercelWebhookController(
        IConfiguration configuration,
        ILogger<VercelWebhookController> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public class VercelDeploymentPayload
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Url { get; set; }
        public string? State { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? Ready { get; set; }
    }

    public class VercelWebhookPayload
    {
        public VercelDeploymentPayload? Deployment { get; set; }
        public string? UserId { get; set; }
    }

    /// <summary>
    /// Webhook endpoint para recibir notificaciones de deploys de Vercel.
    /// Validates the X-Vercel-Signature header (HMAC-SHA1 of the raw body, hex encoded).
    /// </summary>
    [HttpPost("vercel")]
    public async Task<IActionResult> ReceiveVercelWebhook()
    {
        // Leer el cuerpo del request
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync();

        var signature = Request.Headers["X-Vercel-Signature"].FirstOrDefault();
        var webhookSecret = _configuration["VERCEL_WEBHOOK_SECRET"];

        // Fail closed: without a configured secret we cannot authenticate the caller.
        if (string.IsNullOrEmpty(webhookSecret))
        {
            _logger.LogWarning("Vercel webhook rechazado: VERCEL_WEBHOOK_SECRET no está configurado");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Webhook not configured" });
        }

        if (string.IsNullOrEmpty(signature))
        {
            _logger.LogWarning("Vercel webhook recibido sin firma");
            return Unauthorized(new { error = "Missing X-Vercel-Signature header" });
        }

        if (!IsValidSignature(body, signature, webhookSecret))
        {
            _logger.LogWarning("Vercel webhook con firma inválida");
            return Unauthorized(new { error = "Invalid signature" });
        }

        _logger.LogInformation("Vercel webhook autenticado correctamente");

        // Parsear el payload
        VercelWebhookPayload? payload;
        try
        {
            payload = System.Text.Json.JsonSerializer.Deserialize<VercelWebhookPayload>(body, 
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parseando payload de Vercel");
            return BadRequest(new { error = "Invalid JSON payload" });
        }

        _logger.LogInformation("VERCEL DEPLOY: {Name} | State: {State} | URL: {Url}",
            payload?.Deployment?.Name,
            payload?.Deployment?.State,
            payload?.Deployment?.Url);

        return Ok(new { received = true, deployment = payload?.Deployment?.Name });
    }

    /// <summary>
    /// Verifies the HMAC-SHA1 of the body against the provided hex signature using a
    /// constant-time comparison. Vercel signs webhooks with HMAC-SHA1 and sends the hex digest
    /// in x-vercel-signature: https://vercel.com/docs/webhooks/webhooks-api#securing-webhooks
    /// </summary>
    private static bool IsValidSignature(string body, string signature, string secret)
    {
        byte[] providedBytes;
        try
        {
            providedBytes = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        using var hmac = new HMACSHA1(Encoding.UTF8.GetBytes(secret));
        var expectedBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(body));

        // FixedTimeEquals returns false for different lengths without leaking timing on content.
        return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }
}
