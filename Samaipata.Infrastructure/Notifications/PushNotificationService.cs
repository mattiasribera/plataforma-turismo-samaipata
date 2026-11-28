using Samaipata.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;
using WebPush;

namespace Samaipata.Infrastructure.Notifications;

public class VapidOptions
{
    public string Subject { get; set; } = "mailto:alerts@visita-samaipata.me";
    public string PublicKey { get; set; } = "";
    public string PrivateKey { get; set; } = "";
}

public class PushNotificationService : IPushNotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly VapidOptions _vapid;
    private readonly ILogger<PushNotificationService> _logger;
    private readonly WebPushClient _pushClient;

    public PushNotificationService(
        ApplicationDbContext db,
        IOptions<VapidOptions> vapidOptions,
        ILogger<PushNotificationService> logger)
    {
        _db = db;
        _vapid = vapidOptions.Value;
        _logger = logger;

        _pushClient = new WebPushClient();
        if (!string.IsNullOrEmpty(_vapid.PublicKey) && !string.IsNullOrEmpty(_vapid.PrivateKey))
        {
            _pushClient.SetVapidDetails(_vapid.Subject, _vapid.PublicKey, _vapid.PrivateKey);
            _logger.LogInformation("PushNotificationService initialized with VAPID keys");
        }
        else
        {
            _logger.LogWarning("PushNotificationService: VAPID keys not configured — push notifications will be skipped");
        }
    }

    public async Task<int> SendRoadAlertAsync(NivelAlerta nivel, string titulo, string? cuerpo, string? zona = null)
    {
        if (string.IsNullOrEmpty(_vapid.PublicKey) || string.IsNullOrEmpty(_vapid.PrivateKey))
        {
            _logger.LogWarning("Skipping push notification: VAPID keys not configured");
            return 0;
        }

        var subscriptions = await _db.PushSubscriptions
            .Where(s => s.Activo && s.EnviosFallidos < 5)
            .ToListAsync();

        if (subscriptions.Count == 0)
        {
            _logger.LogInformation("No active push subscriptions — skipping road alert");
            return 0;
        }

        var payload = new
        {
            title = nivel switch
            {
                NivelAlerta.Cerrado => "🔴 Carretera Cerrada",
                NivelAlerta.Precaucion => "🟡 Precaución en la Carretera",
                _ => titulo
            },
            body = cuerpo ?? "El estado de la carretera ha cambiado.",
            url = "/estado-carretera",
            tag = "road-status",
            nivel = (int)nivel,
            timestamp = DateTime.UtcNow
        };

        var log = new PushNotificationLog
        {
            Tipo = "road_alert",
            Titulo = payload.title,
            Cuerpo = payload.body,
            NivelAlerta = (int)nivel,
            Zona = zona,
            Suscriptores = subscriptions.Count
        };

        int exitosos = 0;
        int fallidos = 0;

        foreach (var sub in subscriptions)
        {
            try
            {
                var pushSubscription = new WebPush.PushSubscription(sub.Endpoint, sub.P256DH, sub.Auth);
                await _pushClient.SendNotificationAsync(pushSubscription, System.Text.Json.JsonSerializer.Serialize(payload));

                exitosos++;
                sub.UltimoEnvio = DateTime.UtcNow;
                sub.EnviosFallidos = 0;
            }
            catch (Exception ex)
            {
                fallidos++;
                sub.EnviosFallidos++;

                if (sub.EnviosFallidos > 10)
                {
                    sub.Activo = false;
                    _logger.LogWarning("Deactivated push subscription after {Count} failures: {Endpoint}", sub.EnviosFallidos, sub.Endpoint);
                }

                _logger.LogWarning(ex, "Failed to send push notification to {Endpoint}", sub.Endpoint);
            }
        }

        log.Exitosos = exitosos;
        log.Fallidos = fallidos;

        _db.PushNotificationLogs.Add(log);
        await _db.SaveChangesAsync();

        _logger.LogInformation(
            "Road alert push sent: {Title} — {Exitosos}/{Total} delivered",
            payload.title, exitosos, subscriptions.Count);

        return exitosos;
    }

    public async Task<int> SendTestNotificationAsync()
    {
        if (string.IsNullOrEmpty(_vapid.PublicKey) || string.IsNullOrEmpty(_vapid.PrivateKey))
        {
            throw new InvalidOperationException("VAPID keys not configured");
        }

        return await SendRoadAlertAsync(NivelAlerta.Libre, "🧪 Test de Notificación", "Esta es una notificación de prueba del sistema Samaipata Turismo.");
    }
}
