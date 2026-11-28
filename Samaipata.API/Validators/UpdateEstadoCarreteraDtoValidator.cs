using FluentValidation;
using Samaipata.API.DTOs;

namespace Samaipata.API.Validators;

public class UpdateEstadoCarreteraDtoValidator : AbstractValidator<UpdateEstadoCarreteraDto>
{
    public UpdateEstadoCarreteraDtoValidator()
    {
        RuleFor(x => x.NivelAlerta)
            .InclusiveBetween(1, 3)
            .WithMessage("El nivel de alerta debe ser 1 (Libre), 2 (Precaución) o 3 (Cerrado)");

        RuleFor(x => x.MensajeDetalle)
            .MaximumLength(500).WithMessage("El mensaje detalle no puede superar los 500 caracteres");

        RuleFor(x => x.OverrideReason)
            .MaximumLength(300).WithMessage("La razón del override no puede superar los 300 caracteres");
    }
}
