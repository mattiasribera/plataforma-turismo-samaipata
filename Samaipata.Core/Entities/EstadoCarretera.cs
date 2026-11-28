namespace Samaipata.Core.Entities;

public enum NivelAlerta
{
    Libre = 1,
    Precaucion = 2,
    Cerrado = 3
}

public class EstadoCarretera
{
    public int Id { get; set; } = 1;
    
    public NivelAlerta NivelAlerta { get; set; } = NivelAlerta.Libre;
    
    public string? MensajeDetalle { get; set; }

    public string? MensajeGeneral
    {
        get => MensajeDetalle;
        set => MensajeDetalle = value;
    }
    
    public DateTime FechaActualizacion { get; set; } = DateTime.UtcNow;
    
    public string? ActualizadoPor { get; set; }

    /// Estado por tramo de la ruta. JSON: { "sc-la-guardia": 1, "bermejo-cuevas": 3, ... }
    public string? TramosJson { get; set; }

    // ═══════════════════════════════════════════════════════════════
    // Override Manual - Respetar al humano sobre la máquina
    // ═══════════════════════════════════════════════════════════════
    
    /// TRUE si un administrador cambió manualmente el estado
    public bool TieneOverrideManual { get; set; } = false;
    
    /// Quién realizó el override manual (email del admin)
    public string? OverridePor { get; set; }
    
    /// Cuándo se realizó el override (UTC)
    public DateTime? OverrideFecha { get; set; }
    
    /// Cuándo expira el override (UTC) - NULL = expira nunca
    public DateTime? OverrideExpira { get; set; }
    
    /// Nivel de alerta del override manual (para comparar con ABC)
    public NivelAlerta? OverrideNivel { get; set; }
    
    /// Tramo específico del override (NULL = override general)
    public string? OverrideZona { get; set; }
    
    /// Razón/motivo del override manual (para auditoría)
    public string? OverrideReason { get; set; }

    /// Verifica si el override está activo y no ha expirado
    public bool OverrideEstaActivo => TieneOverrideManual 
        && (OverrideExpira == null || OverrideExpira > DateTime.UtcNow);
}
