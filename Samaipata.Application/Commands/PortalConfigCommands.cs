using MediatR;

namespace Samaipata.Application.Commands;

public record GetPortalConfigQuery : IRequest<PortalConfigDto>;
public record UpdatePortalConfigCommand(PortalConfigDto Dto) : IRequest<PortalConfigDto>;

public class PortalConfigDto
{
    public int Id { get; set; }
    public string? SeoTitulo { get; set; }
    public string? SeoDescripcion { get; set; }
    public string? SeoKeywords { get; set; }
    public string? OgImage { get; set; }
    public string? TwitterCard { get; set; }
    public string? GoogleAnalyticsId { get; set; }
    public string? MetaPixelId { get; set; }
    public string? ContactoEmail { get; set; }
    public string? ContactoTelefono { get; set; }
    public string? ContactoWhatsApp { get; set; }
    public string? RedesFacebook { get; set; }
    public string? RedesInstagram { get; set; }
    public string? RedesTwitter { get; set; }
    public string? RedesYoutube { get; set; }
    public string? FooterCopyright { get; set; }
    public string? FooterLinks { get; set; }
    public string? HeroImage1Url { get; set; }
    public string? HeroImage2Url { get; set; }
    public string? HeroImage3Url { get; set; }
    public string? HeroImage1PublicId { get; set; }
    public string? HeroImage2PublicId { get; set; }
    public string? HeroImage3PublicId { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}
