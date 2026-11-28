using System.ComponentModel.DataAnnotations;
using Samaipata.Core.Entities;

namespace Samaipata.API.DTOs;

/// DTO para crear una alerta local
public class AlertaCreateDto
{
    [Required(ErrorMessage = "El título es obligatorio")]
    [MaxLength(200)]
    public string Titulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción es obligatoria")]
    [MaxLength(1000)]
    public string Descripcion { get; set; } = string.Empty;

    [Required]
    public TipoAlerta Tipo { get; set; }

    [Required]
    public SeveridadAlerta Severidad { get; set; }

    [MaxLength(200)]
    public string? ZonaAfectada { get; set; }

    public DateTime? FechaFin { get; set; }
}
