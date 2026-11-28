using FluentValidation;
using Samaipata.Application.Commands;

namespace Samaipata.Application.Validators;

public class CreateNoticiaCommandValidator : AbstractValidator<CreateNoticiaCommand>
{
    public CreateNoticiaCommandValidator()
    {
        RuleFor(x => x.Titulo)
            .NotEmpty().WithMessage("El título es obligatorio")
            .MaximumLength(200).WithMessage("El título no puede superar los 200 caracteres");

        RuleFor(x => x.ContenidoHtml)
            .NotEmpty().WithMessage("El contenido es obligatorio");

        RuleFor(x => x.Resumen)
            .MaximumLength(500).WithMessage("El resumen no puede superar los 500 caracteres")
            .Unless(x => string.IsNullOrEmpty(x.Resumen));

        RuleFor(x => x.Estado)
            .Must(e => string.IsNullOrEmpty(e) || e == "Borrador" || e == "Publicado")
            .WithMessage("El estado debe ser Borrador o Publicado");
    }
}

public class UpdateNoticiaCommandValidator : AbstractValidator<UpdateNoticiaCommand>
{
    public UpdateNoticiaCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El Id es obligatorio");

        When(x => x.Titulo != null, () =>
        {
            RuleFor(x => x.Titulo!)
                .NotEmpty().WithMessage("El título no puede estar vacío")
                .MaximumLength(200).WithMessage("El título no puede superar los 200 caracteres");
        });

        When(x => x.Resumen != null, () =>
        {
            RuleFor(x => x.Resumen!)
                .MaximumLength(500).WithMessage("El resumen no puede superar los 500 caracteres");
        });

        When(x => x.ContenidoHtml != null, () =>
        {
            RuleFor(x => x.ContenidoHtml!)
                .NotEmpty().WithMessage("El contenido no puede estar vacío");
        });

        When(x => x.Estado != null, () =>
        {
            RuleFor(x => x.Estado!)
                .Must(e => e == "Borrador" || e == "Publicado")
                .WithMessage("El estado debe ser Borrador o Publicado");
        });
    }
}
