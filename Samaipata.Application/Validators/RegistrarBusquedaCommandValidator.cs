using FluentValidation;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Validators;

/// <summary>
/// Same rules as the DataAnnotations on <see cref="RegistrarBusquedaRequestDto"/>, so the command is protected for
/// any caller. Over HTTP the DTO model validation runs first and owns the 400 response shape.
/// </summary>
public class RegistrarBusquedaCommandValidator : AbstractValidator<RegistrarBusquedaCommand>
{
    public RegistrarBusquedaCommandValidator()
    {
        RuleFor(x => x.Termino)
            .Must(t => t != null
                && t.Trim().Length >= RegistrarBusquedaRequestDto.TerminoMinLength
                && t.Trim().Length <= RegistrarBusquedaRequestDto.TerminoMaxLength)
            .WithMessage("El término debe tener entre 2 y 200 caracteres");

        RuleFor(x => x.ResultadosCount)
            .GreaterThanOrEqualTo(0).WithMessage("La cantidad de resultados no puede ser negativa");
    }
}
