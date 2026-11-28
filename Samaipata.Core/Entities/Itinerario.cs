namespace Samaipata.Core.Entities;

public class Itinerario : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Titulo { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? DescripcionCorta { get; set; }

    public string? DescripcionLarga { get; set; }

    public string? ImagenPrincipal { get; set; }

    public int? DuracionDias { get; set; }

    public int? DuracionHoras { get; set; }

    public string? Dificultad { get; set; }

    public decimal? PresupuestoAproximado { get; set; }

    public bool EsDestacado { get; set; } = false;

    public bool EsActivo { get; set; } = true;

    public ICollection<ItinerarioItem> Items { get; set; } = new List<ItinerarioItem>();
}

public class ItinerarioItem : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ItinerarioId { get; set; }
    public Itinerario? Itinerario { get; set; }

    public int DiaNumero { get; set; } = 1;

    public int Orden { get; set; } = 0;

    public string Titulo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public TimeSpan? HoraInicio { get; set; }

    public TimeSpan? HoraFin { get; set; }

    public Guid? AtractivoId { get; set; }
    public Atractivo? Atractivo { get; set; }

    public string? Notas { get; set; }
}
