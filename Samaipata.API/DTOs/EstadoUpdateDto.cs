using System.ComponentModel.DataAnnotations;

namespace Samaipata.API.DTOs;

/// DTO para actualizar rápidamente el estado operativo de un atractivo
public class EstadoUpdateDto
{
    [Required]
    public bool EsActivo { get; set; }

    [MaxLength(300)]
    public string? NotaCierre { get; set; }
}
