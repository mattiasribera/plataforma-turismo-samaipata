namespace Samaipata.API.DTOs;

public class AddImagenDto
{
    public string PublicId { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool EsPrincipal { get; set; }
}
