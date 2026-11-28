using System.ComponentModel.DataAnnotations;

namespace Samaipata.Application.DTOs;

/// <summary>Values the public web reports and the dashboard reads from <c>MetricasVisita</c>.</summary>
public static class TelemetriaValores
{
    public const string TipoServicio = "Servicio";
    public const string TipoAtractivo = "Atractivo";
    public const string AccionWhatsApp = "WhatsAppClick";
    public const string AccionLlamada = "LlamadaClick";

    /// <summary>Accepted entity types (case-sensitive).</summary>
    public static readonly IReadOnlyList<string> Tipos = [TipoServicio, TipoAtractivo];

    /// <summary>Accepted actions (case-sensitive).</summary>
    public static readonly IReadOnlyList<string> Acciones = [AccionWhatsApp, AccionLlamada];
}

/// <summary>
/// Body of <c>POST /api/v1/telemetria/interaccion</c>, sent by the public web on WhatsApp and call clicks.
/// Invalid values answer 400 <c>ValidationProblemDetails</c> through model validation.
/// </summary>
public class InteraccionRequestDto
{
    [Required(ErrorMessage = "La entidad es obligatoria")]
    [NotEmptyGuid(ErrorMessage = "La entidad es obligatoria")]
    public Guid? EntidadId { get; set; }

    [Required(ErrorMessage = "El tipo de entidad es obligatorio")]
    [AllowedValues(TelemetriaValores.TipoServicio, TelemetriaValores.TipoAtractivo,
        ErrorMessage = "El tipo de entidad debe ser Servicio o Atractivo")]
    public string? TipoEntidad { get; set; }

    [Required(ErrorMessage = "La acción es obligatoria")]
    [AllowedValues(TelemetriaValores.AccionWhatsApp, TelemetriaValores.AccionLlamada,
        ErrorMessage = "La acción debe ser WhatsAppClick o LlamadaClick")]
    public string? Accion { get; set; }
}

/// <summary>Rejects <see cref="Guid.Empty"/>; null is left to <see cref="RequiredAttribute"/>.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class NotEmptyGuidAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is not Guid guid || guid != Guid.Empty;
}
