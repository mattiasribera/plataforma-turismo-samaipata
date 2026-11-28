using FluentValidation;
using Samaipata.API.DTOs;

namespace Samaipata.API.Validators;

public class UpdatePortalConfigDtoValidator : AbstractValidator<UpdatePortalConfigDto>
{
    public UpdatePortalConfigDtoValidator()
    {
        RuleFor(x => x.SeoTitulo)
            .MaximumLength(70).WithMessage("El SEO título no puede superar los 70 caracteres");

        RuleFor(x => x.SeoDescripcion)
            .MaximumLength(160).WithMessage("La SEO descripción no puede superar los 160 caracteres");

        RuleFor(x => x.SeoKeywords)
            .MaximumLength(300).WithMessage("Las SEO keywords no pueden superar los 300 caracteres");

        RuleFor(x => x.OgImage)
            .MaximumLength(500).WithMessage("La URL de OG image no puede superar los 500 caracteres");

        RuleFor(x => x.GoogleAnalyticsId)
            .MaximumLength(50).WithMessage("El Google Analytics ID no puede superar los 50 caracteres")
            .Matches(@"^(G|UA|AW)-\w+$")
            .When(x => !string.IsNullOrWhiteSpace(x.GoogleAnalyticsId))
            .WithMessage("El Google Analytics ID debe tener un formato válido (G-XXXXX o UA-XXXXX)");

        RuleFor(x => x.MetaPixelId)
            .MaximumLength(50).WithMessage("El Meta Pixel ID no puede superar los 50 caracteres");

        RuleFor(x => x.ContactoEmail)
            .EmailAddress().WithMessage("El email de contacto no tiene un formato válido")
            .MaximumLength(200).WithMessage("El email de contacto no puede superar los 200 caracteres")
            .When(x => !string.IsNullOrWhiteSpace(x.ContactoEmail));

        RuleFor(x => x.ContactoTelefono)
            .MaximumLength(30).WithMessage("El teléfono de contacto no puede superar los 30 caracteres");

        RuleFor(x => x.ContactoWhatsApp)
            .MaximumLength(20).WithMessage("El WhatsApp de contacto no puede superar los 20 caracteres")
            .Matches(@"^[\d\s\+\-\(\)]+$")
            .When(x => !string.IsNullOrWhiteSpace(x.ContactoWhatsApp))
            .WithMessage("El WhatsApp solo debe contener números, espacios, +, - y ()");

        RuleFor(x => x.RedesFacebook)
            .MaximumLength(500).WithMessage("La URL de Facebook no puede superar los 500 caracteres");

        RuleFor(x => x.RedesInstagram)
            .MaximumLength(500).WithMessage("La URL de Instagram no puede superar los 500 caracteres");

        RuleFor(x => x.RedesTwitter)
            .MaximumLength(500).WithMessage("La URL de Twitter no puede superar los 500 caracteres");

        RuleFor(x => x.RedesYoutube)
            .MaximumLength(500).WithMessage("La URL de YouTube no puede superar los 500 caracteres");
    }
}
