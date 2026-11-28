using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Core.Interfaces;
using Samaipata.Core.Entities;

namespace Samaipata.Application.Handlers;

public class GetPortalConfigHandler : IRequestHandler<GetPortalConfigQuery, PortalConfigDto>
{
    private readonly IUnitOfWork _uow;

    public GetPortalConfigHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PortalConfigDto> Handle(GetPortalConfigQuery request, CancellationToken ct)
    {
        var config = await _uow.PortalConfig.GetSingletonAsync();
        if (config == null)
        {
            config = new PortalConfig();
            await _uow.PortalConfig.AddAsync(config);
            await _uow.SaveChangesAsync(ct);
        }
        return Map(config);
    }

    private static PortalConfigDto Map(PortalConfig c) => new()
    {
        Id = c.Id, SeoTitulo = c.SeoTitulo, SeoDescripcion = c.SeoDescripcion,
        SeoKeywords = c.SeoKeywords, OgImage = c.OgImage, TwitterCard = c.TwitterCard,
        GoogleAnalyticsId = c.GoogleAnalyticsId, MetaPixelId = c.MetaPixelId,
        ContactoEmail = c.ContactoEmail, ContactoTelefono = c.ContactoTelefono,
        ContactoWhatsApp = c.ContactoWhatsApp,
        RedesFacebook = c.RedesFacebook, RedesInstagram = c.RedesInstagram,
        RedesTwitter = c.RedesTwitter, RedesYoutube = c.RedesYoutube,
        FooterCopyright = c.FooterCopyright, FooterLinks = c.FooterLinks,
        HeroImage1Url = c.HeroImage1Url, HeroImage2Url = c.HeroImage2Url, HeroImage3Url = c.HeroImage3Url,
        HeroImage1PublicId = c.HeroImage1PublicId, HeroImage2PublicId = c.HeroImage2PublicId, HeroImage3PublicId = c.HeroImage3PublicId,
        UpdatedAt = c.UpdatedAt, UpdatedBy = c.UpdatedBy
    };
}

public class UpdatePortalConfigHandler : IRequestHandler<UpdatePortalConfigCommand, PortalConfigDto>
{
    private readonly IUnitOfWork _uow;

    public UpdatePortalConfigHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<PortalConfigDto> Handle(UpdatePortalConfigCommand request, CancellationToken ct)
    {
        var existing = await _uow.PortalConfig.GetSingletonAsync();
        var config = existing ?? new PortalConfig();
        bool isNew = existing == null;

        var dto = request.Dto;
        if (dto.SeoTitulo != null) config.SeoTitulo = dto.SeoTitulo;
        if (dto.SeoDescripcion != null) config.SeoDescripcion = dto.SeoDescripcion;
        if (dto.SeoKeywords != null) config.SeoKeywords = dto.SeoKeywords;
        if (dto.OgImage != null) config.OgImage = dto.OgImage;
        if (dto.TwitterCard != null) config.TwitterCard = dto.TwitterCard;
        if (dto.GoogleAnalyticsId != null) config.GoogleAnalyticsId = dto.GoogleAnalyticsId;
        if (dto.MetaPixelId != null) config.MetaPixelId = dto.MetaPixelId;
        if (dto.ContactoEmail != null) config.ContactoEmail = dto.ContactoEmail;
        if (dto.ContactoTelefono != null) config.ContactoTelefono = dto.ContactoTelefono;
        if (dto.ContactoWhatsApp != null) config.ContactoWhatsApp = dto.ContactoWhatsApp;
        if (dto.RedesFacebook != null) config.RedesFacebook = dto.RedesFacebook;
        if (dto.RedesInstagram != null) config.RedesInstagram = dto.RedesInstagram;
        if (dto.RedesTwitter != null) config.RedesTwitter = dto.RedesTwitter;
        if (dto.RedesYoutube != null) config.RedesYoutube = dto.RedesYoutube;
        if (dto.FooterCopyright != null) config.FooterCopyright = dto.FooterCopyright;
        if (dto.FooterLinks != null) config.FooterLinks = dto.FooterLinks;
        if (dto.HeroImage1Url != null) config.HeroImage1Url = dto.HeroImage1Url;
        if (dto.HeroImage1PublicId != null) config.HeroImage1PublicId = dto.HeroImage1PublicId;
        if (dto.HeroImage2Url != null) config.HeroImage2Url = dto.HeroImage2Url;
        if (dto.HeroImage2PublicId != null) config.HeroImage2PublicId = dto.HeroImage2PublicId;
        if (dto.HeroImage3Url != null) config.HeroImage3Url = dto.HeroImage3Url;
        if (dto.HeroImage3PublicId != null) config.HeroImage3PublicId = dto.HeroImage3PublicId;

        config.UpdatedAt = DateTime.UtcNow;

        if (isNew) await _uow.PortalConfig.AddAsync(config);
        await _uow.SaveChangesAsync(ct);

        return Map(config);
    }

    private static PortalConfigDto Map(PortalConfig c) => new()
    {
        Id = c.Id, SeoTitulo = c.SeoTitulo, SeoDescripcion = c.SeoDescripcion,
        SeoKeywords = c.SeoKeywords, OgImage = c.OgImage, TwitterCard = c.TwitterCard,
        GoogleAnalyticsId = c.GoogleAnalyticsId, MetaPixelId = c.MetaPixelId,
        ContactoEmail = c.ContactoEmail, ContactoTelefono = c.ContactoTelefono,
        ContactoWhatsApp = c.ContactoWhatsApp,
        RedesFacebook = c.RedesFacebook, RedesInstagram = c.RedesInstagram,
        RedesTwitter = c.RedesTwitter, RedesYoutube = c.RedesYoutube,
        FooterCopyright = c.FooterCopyright, FooterLinks = c.FooterLinks,
        HeroImage1Url = c.HeroImage1Url, HeroImage2Url = c.HeroImage2Url,
        HeroImage1PublicId = c.HeroImage1PublicId, HeroImage2PublicId = c.HeroImage2PublicId,
        UpdatedAt = c.UpdatedAt, UpdatedBy = c.UpdatedBy
    };
}
