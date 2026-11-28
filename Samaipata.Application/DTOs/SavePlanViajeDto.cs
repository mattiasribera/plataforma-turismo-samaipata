namespace Samaipata.Application.DTOs;

/// <summary>DTO para crear o actualizar un plan de viaje (upsert).</summary>
public class SavePlanViajeDto
{
    public string DeviceToken { get; set; } = string.Empty;
    public string? Email { get; set; }
    public List<SavePlanViajeItemDto> Items { get; set; } = new();
}

/// <summary>DTO para un ítem dentro del plan de viaje.</summary>
public class SavePlanViajeItemDto
{
    public Guid AtractivoId { get; set; }
    public int Orden { get; set; }
    public bool Visitado { get; set; } = false;
    public string? Notas { get; set; }
}
