namespace Samaipata.API.DTOs;

/// DTO para registrar un click en WhatsApp y retornar el enlace formateado
public class WhatsAppRedirectDto
{
    public string NumeroWhatsApp { get; set; } = string.Empty;
    public string NombreEntidad { get; set; } = string.Empty;
    public string TipoEntidad { get; set; } = string.Empty; // "atractivo" o "servicio"
    public Guid EntidadId { get; set; }
    public string? SessionId { get; set; }
}
