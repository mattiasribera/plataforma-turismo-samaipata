namespace Samaipata.API.DTOs;

public class PortalConfigDto
{
    public int Id { get; set; }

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
    public string? HeroImage2Url { get; set; }

    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public class UpdatePortalConfigDto
{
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
    public string? HeroImage2Url { get; set; }
    public string? HeroImage3Url { get; set; }
}

public class MediaAssetDto
{
    public string PublicId { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? Folder { get; set; }
    public long? SizeBytes { get; set; }
    public string? Format { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UploadResponseDto
{
    public string PublicId { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? Folder { get; set; }
}
