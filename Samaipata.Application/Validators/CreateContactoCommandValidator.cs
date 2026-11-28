using FluentValidation;
using Samaipata.Application.Commands;

namespace Samaipata.Application.Validators;

/// <summary>
/// Same rules and messages as the DataAnnotations on the API's <c>ContactoCreateDto</c>, so the command is
/// protected for any caller. Over HTTP the DTO model validation runs first and owns the 400 response shape.
/// </summary>
public class CreateContactoCommandValidator : AbstractValidator<CreateContactoCommand>
{
    public CreateContactoCommandValidator()
    {
        RuleFor(x => x.Nombre)
            .MaximumLength(150).WithMessage("El nombre no puede superar los 150 caracteres");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es obligatorio")
            .EmailAddress().WithMessage("El email no tiene un formato válido")
            .MaximumLength(254).WithMessage("El email no puede superar los 254 caracteres");

        RuleFor(x => x.Telefono)
            .MaximumLength(30).WithMessage("El teléfono no puede superar los 30 caracteres");

        RuleFor(x => x.Mensaje)
            .MaximumLength(2000).WithMessage("El mensaje no puede superar los 2000 caracteres");
    }
}
