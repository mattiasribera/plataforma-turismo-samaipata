import apiClient from '../lib/api/axios-client';

export interface PortalConfig {
  seoTitulo: string;
  seoDescripcion: string;
  seoKeywords: string;
  siteTitle?: string;
  siteDescription?: string;
  keywords?: string;
  ogImage: string;
  twitterCard: string;
  googleAnalyticsId: string;
  metaPixelId: string;
  contactoEmail: string;
  contactoTelefono: string;
  contactoWhatsApp: string;
  contactEmail?: string;
  contactPhone?: string;
  contactWhatsApp?: string;
  footerCopyright: string;
  footerLinks: { label: string; url: string }[];
  redesFacebook: string;
  redesInstagram: string;
  redesTwitter: string;
  redesYoutube: string;
  updatedAt: string;
  actualizadoPor: string | null;
  heroImage1Url: string;
  heroImage2Url: string;
}

const DEFAULT_CONFIG: PortalConfig = {
  seoTitulo: '',
  seoDescripcion: '',
  seoKeywords: '',
  ogImage: '',
  twitterCard: 'summary_large_image',
  googleAnalyticsId: '',
  metaPixelId: '',
  contactoEmail: '',
  contactoTelefono: '',
  contactoWhatsApp: '',
  footerCopyright: '',
  footerLinks: [],
  redesFacebook: '',
  redesInstagram: '',
  redesTwitter: '',
  redesYoutube: '',
  updatedAt: '',
  actualizadoPor: null,
  heroImage1Url: '',
  heroImage2Url: '',
};

export const configService = {
  async get(): Promise<PortalConfig> {
    try {
      const data = await apiClient.get<PortalConfig>('/v1/config');
      return data ?? DEFAULT_CONFIG;
    } catch {
      return DEFAULT_CONFIG;
    }
  },

  async save(data: Partial<PortalConfig>): Promise<PortalConfig> {
    return apiClient.put<PortalConfig>('/v1/config', data);
  },
};
