namespace Samaipata.API.DTOs;

public class AuditoriaQueryParams
{
    public string? UsuarioEmail { get; set; }
    public string? Accion { get; set; }
    public string? Entidad { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 30;
}

public class AccesosQueryParams
{
    public string? Email { get; set; }
    public bool? SoloFallidos { get; set; }
    public bool? SoloExitos { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 30;
}
