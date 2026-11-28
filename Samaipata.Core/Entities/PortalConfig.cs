namespace Samaipata.Core.Entities;

/// <summary>
/// Configuración general del portal (SEO, redes sociales, contacto)
/// </summary>
public class PortalConfig
{
    public int Id { get; set; } = 1;

    // SEO
    public string? SeoTitulo { get; set; }
    public string? SeoDescripcion { get; set; }
    public string? SeoKeywords { get; set; }

    // Social
    public string? OgImage { get; set; }
    public string? TwitterCard { get; set; }

    // Analytics
    public string? GoogleAnalyticsId { get; set; }
    public string? MetaPixelId { get; set; }

    // Contacto
    public string? ContactoEmail { get; set; }
    public string? ContactoTelefono { get; set; }
    public string? ContactoWhatsApp { get; set; }

    // Redes sociales
    public string? RedesFacebook { get; set; }
    public string? RedesInstagram { get; set; }
    public string? RedesTwitter { get; set; }
    public string? RedesYoutube { get; set; }

    // Footer
    public string? FooterCopyright { get; set; }
    public string? FooterLinks { get; set; }

    // Home Hero Images
    public string? HeroImage1Url { get; set; }
    public string? HeroImage1PublicId { get; set; }
    public string? HeroImage2Url { get; set; }
    public string? HeroImage2PublicId { get; set; }
    public string? HeroImage3Url { get; set; }
    public string? HeroImage3PublicId { get; set; }

    // Metadata
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
}
