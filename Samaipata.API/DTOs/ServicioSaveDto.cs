using System.ComponentModel.DataAnnotations;

namespace Samaipata.API.DTOs;

public class ServicioSaveDto
{
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [MinLength(3, ErrorMessage = "El nombre debe tener al menos 3 caracteres")]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Descripcion { get; set; }
    
    [MaxLength(50)]
    public string? Subcategoria { get; set; }
    
    public List<ImagenDto>? Imagenes { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "El precio mínimo no puede ser negativo")]
    public decimal? PrecioDesde { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "El precio máximo no puede ser negativo")]
    public decimal? PrecioHasta { get; set; }
    
    [MaxLength(100)]
    public string? HorarioAtencion { get; set; }
    public bool EsActivo { get; set; } = true;
    public bool EsDestacado { get; set; } = false;
    
    [MaxLength(30)]
    [Phone(ErrorMessage = "Formato de WhatsApp inválido")]
    public string? WhatsApp { get; set; }
    
    [MaxLength(30)]
    [Phone(ErrorMessage = "Formato de teléfono inválido")]
    public string? Telefono { get; set; }
    
    [MaxLength(255)]
    public string? Direccion { get; set; }
    
    [Range(-90, 90, ErrorMessage = "Latitud debe estar entre -90 y 90")]
    public double? Latitud { get; set; }

    [Range(-180, 180, ErrorMessage = "Longitud debe estar entre -180 y 180")]
    public double? Longitud { get; set; }

    public Guid? UbicacionId { get; set; }
    public Guid? CategoriaId { get; set; }
}
