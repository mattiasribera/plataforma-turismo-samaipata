namespace Samaipata.Core.Entities;

/// <summary>
/// Representa un plan de viaje creado por un usuario ("Mi Viaje").
/// Se identifica por DeviceToken para persistencia entre sesiones.
/// </summary>
public class PlanViaje : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Token único del dispositivo/usuario anónimo.</summary>
    public string DeviceToken { get; set; } = string.Empty;

    /// <summary>Email opcional del usuario para recuperación.</summary>
    public string? Email { get; set; }

    /// <summary>Colección de ítems del plan de viaje.</summary>
    public ICollection<PlanViajeItem> Items { get; set; } = new List<PlanViajeItem>();
}

/// <summary>
/// Representa un atractivo guardado dentro de un plan de viaje.
/// </summary>
public class PlanViajeItem : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PlanViajeId { get; set; }
    public PlanViaje? PlanViaje { get; set; }

    /// <summary>ID del atractivo asociado.</summary>
    public Guid AtractivoId { get; set; }

    /// <summary>Orden de preferencia definido por el usuario.</summary>
    public int Orden { get; set; }

    /// <summary>Indica si el usuario ya visitó este lugar.</summary>
    public bool Visitado { get; set; } = false;

    /// <summary>Notas personales del usuario sobre este destino.</summary>
    public string? Notas { get; set; }
}
