using FluentValidation;
using Samaipata.Application.DTOs;

namespace Samaipata.API.Validators;

/// <summary>
/// Request validation for PUT carretera tramos (legacy and v1): at least one section, and every section's
/// <c>NivelAlerta</c> must be 1-3 (same message as PUT estado). Called explicitly by the controllers so the
/// answer is a <c>ValidationProblemDetails</c>.
/// </summary>
public class UpdateCarreteraTramosDtoValidator : AbstractValidator<UpdateCarreteraTramosDto>
{
    public UpdateCarreteraTramosDtoValidator()
    {
        RuleFor(x => x.Tramos)
            .NotEmpty()
            .WithMessage("Debe enviar al menos un tramo");

        RuleForEach(x => x.Tramos).ChildRules(tramo =>
            tramo.RuleFor(t => t.NivelAlerta)
                .InclusiveBetween(1, 3)
                .WithMessage("El nivel de alerta debe ser 1 (Libre), 2 (Precaución) o 3 (Cerrado)"));
    }
}
