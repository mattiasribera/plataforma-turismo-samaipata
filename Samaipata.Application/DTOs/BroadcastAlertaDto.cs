namespace Samaipata.Application.DTOs;

public class BroadcastAlertaDto
{
    public string Mensaje { get; set; } = string.Empty;
    public string Severidad { get; set; } = "Info";
    public string? Titulo { get; set; }
    public string? ZonaAfectada { get; set; }
}
