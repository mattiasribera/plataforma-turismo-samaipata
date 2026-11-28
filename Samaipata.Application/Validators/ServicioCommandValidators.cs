using FluentValidation;
using Samaipata.Application.Commands;

namespace Samaipata.Application.Validators;

/// <summary>
/// Rules of the former API ServicioValidator (same property names and messages). Over HTTP the request DTO
/// DataAnnotations run first; failures here answer through GlobalExceptionHandler (<c>{ "errors": { ... } }</c>),
/// exactly as the old service did when it threw the validator's ValidationException.
/// </summary>
public abstract class ServicioWriteFieldsValidator<T> : AbstractValidator<T> where T : ServicioWriteFields
{
    protected ServicioWriteFieldsValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio")
            .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres");

        RuleFor(x => x.Telefono)
            .Matches(@"^[\d\s\+]+$")
            .When(x => !string.IsNullOrWhiteSpace(x.Telefono))
            .WithMessage("El teléfono solo debe contener números, espacios y el símbolo +");
    }
}

public class CreateServicioCommandValidator : ServicioWriteFieldsValidator<CreateServicioCommand>
{
}

public class UpdateServicioCommandValidator : ServicioWriteFieldsValidator<UpdateServicioCommand>
{
}
