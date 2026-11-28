namespace Samaipata.API.DTOs;

public class ContactoDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Mensaje { get; set; }
    public DateTime CreatedAt { get; set; }
}
