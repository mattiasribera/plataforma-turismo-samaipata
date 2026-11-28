namespace Samaipata.Application.DTOs;

public class AuditoriaResponse
{
    public List<LogActividadDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageSize { get; set; }
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
}

public class AccesosResponse
{
    public List<LogAccesoDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageSize { get; set; }
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
}

public class LogActividadDto
{
    public Guid Id { get; set; }
    public Guid? UsuarioId { get; set; }
    public string EmailUsuario { get; set; } = string.Empty;
    public string NombreUsuario { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public Guid? EntidadId { get; set; }
    public string? DatosAnterioresJson { get; set; }
    public string? DatosNuevosJson { get; set; }
    public DateTime Fecha { get; set; }
}

public class LogAccesoDto
{
    public Guid Id { get; set; }
    public Guid? UsuarioId { get; set; }
    public string EmailIntentado { get; set; } = string.Empty;
    public string DireccionIp { get; set; } = string.Empty;
    public string Navegador { get; set; } = string.Empty;
    public string Resultado { get; set; } = string.Empty;
    public string? MensajeError { get; set; }
    public DateTime Fecha { get; set; }
}
