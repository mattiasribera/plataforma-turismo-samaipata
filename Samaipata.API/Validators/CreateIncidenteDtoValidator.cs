using FluentValidation;
using Samaipata.API.DTOs;

namespace Samaipata.API.Validators;

public class CreateIncidenteDtoValidator : AbstractValidator<CreateIncidenteDto>
{
    public CreateIncidenteDtoValidator()
    {
        RuleFor(x => x.Ruta)
            .NotEmpty().WithMessage("La ruta es obligatoria")
            .MaximumLength(20).WithMessage("La ruta no puede superar los 20 caracteres");

        RuleFor(x => x.Tramo)
            .NotEmpty().WithMessage("El tramo es obligatorio")
            .MaximumLength(100).WithMessage("El tramo no puede superar los 100 caracteres");

        RuleFor(x => x.Zona)
            .NotEmpty().WithMessage("La zona es obligatoria")
            .MaximumLength(200).WithMessage("La zona no puede superar los 200 caracteres");

        RuleFor(x => x.NivelAlerta)
            .InclusiveBetween(1, 3)
            .WithMessage("El nivel de alerta debe ser 1 (Libre), 2 (Precaución) o 3 (Cerrado)");

        RuleFor(x => x.Latitud)
            .InclusiveBetween(-90m, 90m)
            .WithMessage("La latitud debe estar entre -90 y 90");

        RuleFor(x => x.Longitud)
            .InclusiveBetween(-180m, 180m)
            .WithMessage("La longitud debe estar entre -180 y 180");

        RuleFor(x => x.Evento)
            .NotEmpty().WithMessage("El evento es obligatorio")
            .MaximumLength(100).WithMessage("El evento no puede superar los 100 caracteres");

        RuleFor(x => x.Estado)
            .MaximumLength(10).WithMessage("El estado no puede superar los 10 caracteres");

        RuleFor(x => x.Sector)
            .MaximumLength(200).WithMessage("El sector no puede superar los 200 caracteres");

        RuleFor(x => x.Clima)
            .MaximumLength(100).WithMessage("El clima no puede superar los 100 caracteres");

        RuleFor(x => x.Descripcion)
            .MaximumLength(1000).WithMessage("La descripción no puede superar los 1000 caracteres");

        RuleFor(x => x.FotoUrl)
            .MaximumLength(500).WithMessage("La URL de la foto no puede superar los 500 caracteres");

        RuleFor(x => x.HorarioCorte)
            .MaximumLength(100).WithMessage("El horario de corte no puede superar los 100 caracteres");

        RuleFor(x => x.Desvio)
            .MaximumLength(500).WithMessage("El desvío no puede superar los 500 caracteres");
    }
}
