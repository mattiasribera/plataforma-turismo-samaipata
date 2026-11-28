namespace Samaipata.Core.Entities;

public enum TipoAlerta
{
    CaminoCerrado = 0,
    Lluvia = 1,
    Evento = 2,
    Mantenimiento = 3,
    Emergencia = 4,
    Otro = 5
}

public enum SeveridadAlerta
{
    Info = 0,
    Advertencia = 1,
    Critica = 2
}

public class AlertaLocal : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public TipoAlerta Tipo { get; set; }
    public SeveridadAlerta Severidad { get; set; }
    public string? ZonaAfectada { get; set; }
    public DateTime FechaInicio { get; set; } = DateTime.UtcNow;
    public DateTime? FechaFin { get; set; }
    public bool Activa { get; set; } = true;
    public string? CreadaPor { get; set; }
}
