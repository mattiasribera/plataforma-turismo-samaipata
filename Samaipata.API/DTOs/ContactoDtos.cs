using System.ComponentModel.DataAnnotations;

namespace Samaipata.API.DTOs;

/// <summary>
/// Public contact form payload. Only these fields are bound; Id/CreatedAt and
/// audit fields are always set by the server. Unknown fields (e.g. "origen")
/// are ignored by the JSON serializer. These DataAnnotations drive the [ApiController] 400 response;
/// the response DTOs live in Samaipata.Application.DTOs.
/// </summary>
public class ContactoCreateDto
{
    [MaxLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres")]
    public string? Nombre { get; set; }

    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido")]
    [MaxLength(254, ErrorMessage = "El email no puede superar los 254 caracteres")]
    public string Email { get; set; } = string.Empty;

    [MaxLength(30, ErrorMessage = "El teléfono no puede superar los 30 caracteres")]
    public string? Telefono { get; set; }

    [MaxLength(2000, ErrorMessage = "El mensaje no puede superar los 2000 caracteres")]
    public string? Mensaje { get; set; }
}
