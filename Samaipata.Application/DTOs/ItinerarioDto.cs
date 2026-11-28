namespace Samaipata.Application.DTOs;

/// <summary>DTO de respuesta para un itinerario curado por admin.</summary>
public class ItinerarioDto
{
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? DescripcionCorta { get; set; }
    public string? DescripcionLarga { get; set; }
    public string? ImagenPrincipal { get; set; }
    public int? DuracionDias { get; set; }
    public int? DuracionHoras { get; set; }
    public string? Dificultad { get; set; }
    public decimal? PresupuestoAproximado { get; set; }
    public string Moneda { get; set; } = "BOB";
    public bool EsDestacado { get; set; }
    public bool EsActivo { get; set; }
    public int VisitasCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<ItinerarioItemDto> Items { get; set; } = new();
}

/// <summary>DTO de respuesta para un ítem de itinerario.</summary>
public class ItinerarioItemDto
{
    public Guid Id { get; set; }
    public Guid ItinerarioId { get; set; }
    public int DiaNumero { get; set; }
    public int Orden { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public TimeSpan? HoraInicio { get; set; }
    public TimeSpan? HoraFin { get; set; }
    public Guid? AtractivoId { get; set; }
    public string? Notas { get; set; }
}

/// <summary>DTO para crear o actualizar un itinerario.</summary>
public class SaveItinerarioDto
{
    public string Titulo { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? DescripcionCorta { get; set; }
    public string? DescripcionLarga { get; set; }
    public string? ImagenPrincipal { get; set; }
    public int? DuracionDias { get; set; }
    public int? DuracionHoras { get; set; }
    public string? Dificultad { get; set; }
    public decimal? PresupuestoAproximado { get; set; }
    public string? Moneda { get; set; }
    public bool EsDestacado { get; set; }
    public bool EsActivo { get; set; } = true;
    public List<SaveItinerarioItemDto>? Items { get; set; }
}

/// <summary>DTO para un ítem dentro del payload de creación/actualización.</summary>
public class SaveItinerarioItemDto
{
    public int DiaNumero { get; set; } = 1;
    public int Orden { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public TimeSpan? HoraInicio { get; set; }
    public TimeSpan? HoraFin { get; set; }
    public Guid? AtractivoId { get; set; }
    public string? Notas { get; set; }
}
