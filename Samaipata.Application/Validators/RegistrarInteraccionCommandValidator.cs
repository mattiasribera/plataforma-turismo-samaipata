using FluentValidation;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Validators;

/// <summary>
/// Same rules as the DataAnnotations on <see cref="InteraccionRequestDto"/>, so the command is protected for
/// any caller. Over HTTP the DTO model validation runs first and owns the 400 response shape.
/// </summary>
public class RegistrarInteraccionCommandValidator : AbstractValidator<RegistrarInteraccionCommand>
{
    public RegistrarInteraccionCommandValidator()
    {
        RuleFor(x => x.EntidadId)
            .NotEmpty().WithMessage("La entidad es obligatoria");

        RuleFor(x => x.TipoEntidad)
            .Must(t => TelemetriaValores.Tipos.Contains(t))
            .WithMessage("El tipo de entidad debe ser Servicio o Atractivo");

        RuleFor(x => x.Accion)
            .Must(a => TelemetriaValores.Acciones.Contains(a))
            .WithMessage("La acción debe ser WhatsAppClick o LlamadaClick");
    }
}
