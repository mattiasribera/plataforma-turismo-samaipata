using FluentValidation;
using Samaipata.Application.Commands;

namespace Samaipata.Application.Validators;

public class CreateItinerarioCommandValidator : AbstractValidator<CreateItinerarioCommand>
{
    public CreateItinerarioCommandValidator()
    {
        RuleFor(x => x.Dto.Titulo)
            .NotEmpty().WithMessage("El título es obligatorio")
            .MaximumLength(200).WithMessage("El título no puede superar los 200 caracteres");

        RuleFor(x => x.Dto.DescripcionCorta)
            .MaximumLength(500).WithMessage("La descripción corta no puede superar los 500 caracteres");

        RuleFor(x => x.Dto.ImagenPrincipal)
            .MaximumLength(500).WithMessage("La URL de imagen no puede superar los 500 caracteres");

        RuleFor(x => x.Dto.Dificultad)
            .MaximumLength(20).WithMessage("La dificultad no puede superar los 20 caracteres")
            .Must(d => d == null || new[] { "Fácil", "Media", "Difícil", "Experto" }.Contains(d))
            .WithMessage("La dificultad debe ser: Fácil, Media, Difícil o Experto")
            .When(x => !string.IsNullOrEmpty(x.Dto.Dificultad));

        RuleFor(x => x.Dto.PresupuestoAproximado)
            .GreaterThanOrEqualTo(0).WithMessage("El presupuesto no puede ser negativo")
            .When(x => x.Dto.PresupuestoAproximado.HasValue);

        RuleFor(x => x.Dto.Moneda)
            .MaximumLength(3).WithMessage("La moneda debe tener 3 caracteres como máximo")
            .When(x => !string.IsNullOrEmpty(x.Dto.Moneda));

        RuleFor(x => x.Dto.DuracionDias)
            .GreaterThan(0).WithMessage("La duración en días debe ser mayor a 0")
            .When(x => x.Dto.DuracionDias.HasValue);

        RuleFor(x => x.Dto.DuracionHoras)
            .GreaterThan(0).WithMessage("La duración en horas debe ser mayor a 0")
            .When(x => x.Dto.DuracionHoras.HasValue);

        RuleForEach(x => x.Dto.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Titulo)
                .NotEmpty().WithMessage("El título del ítem es obligatorio")
                .MaximumLength(200).WithMessage("El título del ítem no puede superar los 200 caracteres");

            item.RuleFor(i => i.DiaNumero)
                .GreaterThan(0).WithMessage("El número de día debe ser mayor a 0");

            item.RuleFor(i => i.Orden)
                .GreaterThanOrEqualTo(0).WithMessage("El orden debe ser un número válido");

            item.RuleFor(i => i.Descripcion)
                .MaximumLength(2000).WithMessage("La descripción no puede superar los 2000 caracteres")
                .When(i => i.Descripcion != null);

            item.RuleFor(i => i.Notas)
                .MaximumLength(500).WithMessage("Las notas no pueden superar los 500 caracteres")
                .When(i => i.Notas != null);
        });
    }
}

public class UpdateItinerarioCommandValidator : AbstractValidator<UpdateItinerarioCommand>
{
    public UpdateItinerarioCommandValidator()
    {
        RuleFor(x => x.Dto.Titulo)
            .NotEmpty().WithMessage("El título es obligatorio")
            .MaximumLength(200).WithMessage("El título no puede superar los 200 caracteres");

        RuleFor(x => x.Dto.DescripcionCorta)
            .MaximumLength(500).WithMessage("La descripción corta no puede superar los 500 caracteres");

        RuleFor(x => x.Dto.Dificultad)
            .MaximumLength(20).WithMessage("La dificultad no puede superar los 20 caracteres");

        RuleFor(x => x.Dto.PresupuestoAproximado)
            .GreaterThanOrEqualTo(0).WithMessage("El presupuesto no puede ser negativo")
            .When(x => x.Dto.PresupuestoAproximado.HasValue);

        RuleForEach(x => x.Dto.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Titulo)
                .NotEmpty().WithMessage("El título del ítem es obligatorio")
                .MaximumLength(200).WithMessage("El título del ítem no puede superar los 200 caracteres");

            item.RuleFor(i => i.DiaNumero)
                .GreaterThan(0).WithMessage("El número de día debe ser mayor a 0");
        });
    }
}
