using System.ComponentModel.DataAnnotations;

namespace Samaipata.API.DTOs;

public class CategoriaSaveDto
{
    /// <summary>Message for a blank <see cref="Tipo"/> on create and update (checked by the controller).</summary>
    public const string TipoRequiredMessage = "El tipo es obligatorio";

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El slug es obligatorio")]
    [MaxLength(100)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Tipo { get; set; } // Atractivo o Servicio

    [MaxLength(50)]
    public string? Icono { get; set; }

    public int OrdenDisplay { get; set; } = 0;
    public bool EsActiva { get; set; } = true;
}
