using System.ComponentModel.DataAnnotations;

namespace Samaipata.API.DTOs;

/// <summary>DTO para crear o actualizar un plan de viaje (upsert).</summary>
public class SavePlanViajeDto
{
    /// <summary>Token único del dispositivo (obligatorio).</summary>
    [Required(ErrorMessage = "El DeviceToken es obligatorio")]
    [MaxLength(500)]
    public string DeviceToken { get; set; } = string.Empty;

    /// <summary>Email opcional del usuario.</summary>
    [MaxLength(200)]
    [EmailAddress(ErrorMessage = "Formato de email inválido")]
    public string? Email { get; set; }

    /// <summary>Ítems del plan de viaje.</summary>
    [MinLength(1, ErrorMessage = "El plan debe tener al menos un ítem")]
    public List<SavePlanViajeItemDto> Items { get; set; } = new();
}

/// <summary>DTO para un ítem dentro del plan de viaje.</summary>
public class SavePlanViajeItemDto
{
    /// <summary>ID del atractivo a incluir.</summary>
    [Required(ErrorMessage = "El AtractivoId es obligatorio")]
    public Guid AtractivoId { get; set; }

    /// <summary>Orden de preferencia.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "El orden debe ser un número válido")]
    public int Orden { get; set; }

    /// <summary>Indica si ya fue visitado.</summary>
    public bool Visitado { get; set; } = false;

    /// <summary>Notas personales del usuario.</summary>
    [MaxLength(1000, ErrorMessage = "Las notas no pueden superar los 1000 caracteres")]
    public string? Notas { get; set; }
}
