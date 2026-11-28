namespace Samaipata.Core.Entities;

/// <summary>
/// Web Push subscription — almacena la suscripción de un navegador
/// para enviar notificaciones push de emergencia (cierre de carretera, alertas).
/// </summary>
public class PushSubscription
{
    public Guid Id { get; set; }

    /// URL del push service (FCM, APNs, etc.) — identifica al navegador
    public string Endpoint { get; set; } = string.Empty;

    /// Clave pública del navegador (P-256)
    public string P256DH { get; set; } = string.Empty;

    /// Secreto de autenticación del navegador
    public string Auth { get; set; } = string.Empty;

    /// Zona de carretera que le interesa al usuario (null = todas)
    public string? ZonaPreferida { get; set; }

    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public DateTime? UltimoEnvio { get; set; }

    /// Contador de envíos fallidos consecutivos (para cleanup automático)
    public int EnviosFallidos { get; set; }

    /// ¿Está activa? Se desactiva automáticamente tras muchos fallos
    public bool Activo { get; set; } = true;
}

/// <summary>
/// Log de auditoría de notificaciones push enviadas.
/// </summary>
public class PushNotificationLog
{
    public Guid Id { get; set; }

    /// Tipo de notificación: 'road_alert', 'weather', 'emergency', 'test'
    public string Tipo { get; set; } = string.Empty;

    public string Titulo { get; set; } = string.Empty;

    public string? Cuerpo { get; set; }

    /// Nivel de alerta (1=Libre, 2=Precaución, 3=Cerrado)
    public int? NivelAlerta { get; set; }

    /// Zona afectada (si aplica)
    public string? Zona { get; set; }

    /// Cuántos suscriptores recibieron la notificación
    public int Suscriptores { get; set; }

    /// Cuántos llegaron exitosamente
    public int Exitosos { get; set; }

    /// Cuántos fallaron
    public int Fallidos { get; set; }

    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
}
