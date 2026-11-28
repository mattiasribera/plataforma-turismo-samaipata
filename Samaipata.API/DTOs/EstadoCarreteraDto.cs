namespace Samaipata.API.DTOs;

public class UpdateEstadoCarreteraDto
{
    public int NivelAlerta { get; set; }
    public string? MensajeDetalle { get; set; }
    /// Estado por tramo. Ej: { "sc-la-guardia": 1, "bermejo-cuevas": 3 }
    public string? TramosJson { get; set; }
    /// Razón/motivo del override manual (para auditoría)
    public string? OverrideReason { get; set; }
    /// Fecha de expiración del override (UTC). Si no se especifica, usa 6 horas por defecto.
    public DateTime? OverrideExpiresAt { get; set; }
}
