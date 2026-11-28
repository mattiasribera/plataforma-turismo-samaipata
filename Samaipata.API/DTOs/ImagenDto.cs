namespace Samaipata.API.DTOs;

public class ImagenDto
{
    public Guid Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? PublicId { get; set; }
    public int Orden { get; set; }
    public bool EsPrincipal { get; set; }
}
