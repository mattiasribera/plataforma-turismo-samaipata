using System.ComponentModel.DataAnnotations;

namespace Samaipata.API.DTOs;

public class UbicacionSaveDto
{
    [Required]
    [MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Slug { get; set; }

    public double? Latitud { get; set; }
    public double? Longitud { get; set; }

    public string? Direccion { get; set; }
}
