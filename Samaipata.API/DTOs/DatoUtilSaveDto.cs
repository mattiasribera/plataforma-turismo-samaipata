using System.ComponentModel.DataAnnotations;

namespace Samaipata.API.DTOs;

public class DatoUtilSaveDto
{
    [Required(ErrorMessage = "La categoría es obligatoria")]
    [MaxLength(50)]
    public string Categoria { get; set; } = string.Empty;

    [Required(ErrorMessage = "El título es obligatorio")]
    [MaxLength(100)]
    public string Titulo { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Descripcion { get; set; }

    [MaxLength(100)]
    public string? Valor { get; set; }

    [MaxLength(500)]
    public string? Icono { get; set; }

    [MaxLength(50)]
    public string? Telefono { get; set; }

    public double? Latitud { get; set; }

    public double? Longitud { get; set; }

    public int OrdenDisplay { get; set; } = 0;

    public bool EsActivo { get; set; } = true;

    public bool EsEmergencia { get; set; } = false;
}
