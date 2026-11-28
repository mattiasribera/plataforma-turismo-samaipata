using FluentValidation;
using Samaipata.Application.Commands;

namespace Samaipata.Application.Validators;

public class SavePlanViajeCommandValidator : AbstractValidator<SavePlanViajeCommand>
{
    public SavePlanViajeCommandValidator()
    {
        RuleFor(x => x.Dto.DeviceToken)
            .NotEmpty().WithMessage("El DeviceToken es obligatorio")
            .MaximumLength(500).WithMessage("El DeviceToken no puede superar los 500 caracteres");

        RuleFor(x => x.Dto.Email)
            .MaximumLength(200).WithMessage("El email no puede superar los 200 caracteres")
            .EmailAddress().WithMessage("Formato de email inválido")
            .When(x => !string.IsNullOrEmpty(x.Dto.Email));

        RuleFor(x => x.Dto.Items)
            .NotEmpty().WithMessage("El plan debe tener al menos un ítem");

        RuleForEach(x => x.Dto.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.AtractivoId)
                .NotEmpty().WithMessage("El AtractivoId es obligatorio");

            item.RuleFor(i => i.Orden)
                .GreaterThanOrEqualTo(0).WithMessage("El orden debe ser un número válido");

            item.RuleFor(i => i.Notas)
                .MaximumLength(1000).WithMessage("Las notas no pueden superar los 1000 caracteres")
                .When(i => i.Notas != null);
        });
    }
}
