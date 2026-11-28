namespace Samaipata.Application.DTOs;

/// <summary>
/// DTO para visualización de búsquedas fallidas en el dashboard.
/// </summary>
public class BusquedaFallidaDto
{
    public Guid Id { get; set; }
    public string Termino { get; set; } = string.Empty;
    public string? SessionId { get; set; }
    public int Conteo { get; set; }
    public bool Atendida { get; set; }
    public DateTime? FechaAtencion { get; set; }
    public string? NotasAdmin { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Resumen agregado de búsquedas fallidas para identificar tendencias.
/// </summary>
public class BusquedaFallidaResumenDto
{
    public string Termino { get; set; } = string.Empty;
    public int ConteoTotal { get; set; }
    public DateTime PrimeraBusqueda { get; set; }
    public DateTime UltimaBusqueda { get; set; }
    public bool Atendida { get; set; }
}
