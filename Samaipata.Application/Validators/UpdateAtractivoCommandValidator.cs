using FluentValidation;
using Samaipata.Application.Commands;

namespace Samaipata.Application.Validators;

public class UpdateAtractivoCommandValidator : AbstractValidator<UpdateAtractivoCommand>
{
    public UpdateAtractivoCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El ID del atractivo es obligatorio");

        RuleFor(x => x.Dto.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio")
            .MaximumLength(200).WithMessage("El nombre no puede superar los 200 caracteres")
            .When(x => x.Dto.Nombre != null);

        RuleFor(x => x.Dto.Slug)
            .NotEmpty().WithMessage("El slug es obligatorio")
            .MaximumLength(200).WithMessage("El slug no puede superar los 200 caracteres")
            .When(x => x.Dto.Slug != null);

        RuleFor(x => x.Dto.Descripcion)
            .MaximumLength(500).WithMessage("La descripción no puede superar los 500 caracteres");

        RuleFor(x => x.Dto.DescripcionLarga)
            .MaximumLength(5000).WithMessage("La descripción larga no puede superar los 5000 caracteres");

        RuleFor(x => x.Dto.Dificultad)
            .Must(d => d == null || new[] { "Baja", "Media", "Alta", "Extrema" }.Contains(d))
            .WithMessage("La dificultad debe ser Baja, Media, Alta o Extrema");

        RuleFor(x => x.Dto.Latitud)
            .InclusiveBetween(-90.0, 90.0)
            .When(x => x.Dto.Latitud.HasValue)
            .WithMessage("La latitud debe estar entre -90 y 90");

        RuleFor(x => x.Dto.Longitud)
            .InclusiveBetween(-180.0, 180.0)
            .When(x => x.Dto.Longitud.HasValue)
            .WithMessage("La longitud debe estar entre -180 y 180");

        RuleFor(x => x.Dto.PrecioAproximado)
            .GreaterThanOrEqualTo(0)
            .When(x => x.Dto.PrecioAproximado.HasValue)
            .WithMessage("El precio debe ser mayor o igual a 0");

        RuleFor(x => x.Dto.TiempoVisitaMinutos)
            .InclusiveBetween(1, 1440)
            .When(x => x.Dto.TiempoVisitaMinutos.HasValue)
            .WithMessage("El tiempo de visita debe estar entre 1 y 1440 minutos");

        RuleFor(x => x.Dto.AltitudMetros)
            .InclusiveBetween(0, 9000)
            .When(x => x.Dto.AltitudMetros.HasValue)
            .WithMessage("La altitud debe estar entre 0 y 9000 metros");

        RuleFor(x => x.Dto.Puntuacion)
            .InclusiveBetween(0, 5)
            .When(x => x.Dto.Puntuacion.HasValue)
            .WithMessage("La puntuación debe estar entre 0 y 5");

        RuleFor(x => x.Dto.WhatsApp)
            .MaximumLength(20).WithMessage("El WhatsApp no puede superar los 20 caracteres")
            .Matches(@"^[\d\s\+\-\(\)]+$")
            .When(x => !string.IsNullOrWhiteSpace(x.Dto.WhatsApp))
            .WithMessage("El WhatsApp solo debe contener números, espacios, +, - y ()");

        RuleFor(x => x.Dto.Direccion)
            .MaximumLength(255).WithMessage("La dirección no puede superar los 255 caracteres");

        RuleFor(x => x.Dto.MejorEpoca)
            .MaximumLength(200).WithMessage("La mejor época no puede superar los 200 caracteres");

        RuleFor(x => x.Dto.RangoPrecio)
            .MaximumLength(100).WithMessage("El rango de precio no puede superar los 100 caracteres");

        RuleFor(x => x.Dto.PilarSostenibilidad)
            .InclusiveBetween(0, 4)
            .When(x => x.Dto.PilarSostenibilidad.HasValue)
            .WithMessage("El pilar de sostenibilidad debe estar entre 0 y 4");

        RuleForEach(x => x.Dto.Imagenes)
            .ChildRules(imagen =>
            {
                imagen.RuleFor(i => i.Url)
                    .NotEmpty().WithMessage("La URL de la imagen es obligatoria")
                    .MaximumLength(500).WithMessage("La URL de la imagen no puede superar los 500 caracteres");

                imagen.RuleFor(i => i.Orden)
                    .GreaterThanOrEqualTo(0)
                    .When(i => i.Orden.HasValue)
                    .WithMessage("El orden de la imagen debe ser mayor o igual a 0");

                imagen.RuleFor(i => i.PublicId)
                    .MaximumLength(200)
                    .When(i => !string.IsNullOrWhiteSpace(i.PublicId))
                    .WithMessage("El PublicId de la imagen no puede superar los 200 caracteres");
            });
    }
}
