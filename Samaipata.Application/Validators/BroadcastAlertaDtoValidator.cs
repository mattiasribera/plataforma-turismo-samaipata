using FluentValidation;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Validators;

public class BroadcastAlertaDtoValidator : AbstractValidator<BroadcastAlertaDto>
{
    public BroadcastAlertaDtoValidator()
    {
        RuleFor(x => x.Mensaje)
            .NotEmpty().WithMessage("El mensaje es obligatorio")
            .MaximumLength(2000).WithMessage("El mensaje no puede superar los 2000 caracteres");

        RuleFor(x => x.Titulo)
            .MaximumLength(200).WithMessage("El título no puede superar los 200 caracteres");

        RuleFor(x => x.Severidad)
            .NotEmpty().WithMessage("La severidad es obligatoria")
            .MaximumLength(50).WithMessage("La severidad no puede superar los 50 caracteres");

        RuleFor(x => x.ZonaAfectada)
            .MaximumLength(200).WithMessage("La zona afectada no puede superar los 200 caracteres");
    }
}
