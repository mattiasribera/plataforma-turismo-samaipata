namespace Samaipata.Application.DTOs;

/// <summary>DTO de respuesta para un plan de viaje.</summary>
public class PlanViajeDto
{
    public Guid Id { get; set; }
    public string DeviceToken { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<PlanViajeItemDto> Items { get; set; } = new();
}

/// <summary>DTO de respuesta para un ítem del plan de viaje.</summary>
public class PlanViajeItemDto
{
    public Guid Id { get; set; }
    public Guid PlanViajeId { get; set; }
    public Guid AtractivoId { get; set; }
    public int Orden { get; set; }
    public bool Visitado { get; set; }
    public string? Notas { get; set; }
}
