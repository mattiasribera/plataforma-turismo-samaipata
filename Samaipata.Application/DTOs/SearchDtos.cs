using System.ComponentModel.DataAnnotations;

namespace Samaipata.Application.DTOs;

/// <summary>One public search result (GET /api/buscar).</summary>
public class SearchResultDto
{
    public Guid Id { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;
    public int Relevancia { get; set; }
    public string Slug { get; set; } = string.Empty;
}

/// <summary>
/// Search statistics (GET /api/buscar/stats): most searched terms with results (BusquedasRegistradas) and without
/// results (BusquedasFallidas).
/// </summary>
public class BusquedaStatsDto
{
    public List<BusquedaTerminoDto> TopBusquedas { get; set; } = new();
    public List<BusquedaTerminoDto> TopSinResultados { get; set; } = new();
}

/// <summary>One term with its number of searches.</summary>
public class BusquedaTerminoDto
{
    public string Termino { get; set; } = string.Empty;
    public int TotalBusquedas { get; set; }
}

/// <summary>A row matched by the search query, before scoring.</summary>
public record SearchHit(Guid Id, string Nombre, string? Descripcion, string Slug);

/// <summary>
/// Body of <c>POST /api/buscar/log</c>, sent by the public web when a visitor finishes a search. Invalid values
/// answer 400 <c>ValidationProblemDetails</c> through model validation.
/// </summary>
public class RegistrarBusquedaRequestDto
{
    public const int TerminoMinLength = 2;
    public const int TerminoMaxLength = 200;

    [Required(ErrorMessage = "El término es obligatorio")]
    [TrimmedLength(TerminoMinLength, TerminoMaxLength,
        ErrorMessage = "El término debe tener entre 2 y 200 caracteres")]
    public string? Termino { get; set; }

    [Required(ErrorMessage = "La cantidad de resultados es obligatoria")]
    [Range(0, int.MaxValue, ErrorMessage = "La cantidad de resultados no puede ser negativa")]
    public int? ResultadosCount { get; set; }
}

/// <summary>Length bounds checked on the trimmed string; null is left to <see cref="RequiredAttribute"/>.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class TrimmedLengthAttribute : ValidationAttribute
{
    public TrimmedLengthAttribute(int minimumLength, int maximumLength)
    {
        MinimumLength = minimumLength;
        MaximumLength = maximumLength;
    }

    public int MinimumLength { get; }

    public int MaximumLength { get; }

    public override bool IsValid(object? value) =>
        value is not string text || text.Trim().Length is var length && length >= MinimumLength && length <= MaximumLength;
}
