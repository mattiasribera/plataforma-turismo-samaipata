import { Metadata } from 'next';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }): Promise<Metadata> {
  const { locale } = await params;
  const titles: Record<string, string> = {
    es: 'Modo Sin Conexión | Samaipata Turismo',
    en: 'Offline Mode | Samaipata Tourism',
    pt: 'Modo Offline | Samaipata Turismo',
  };
  const descriptions: Record<string, string> = {
    es: 'Descarga las zonas de Samaipata para usar sin internet. Mapa interactivo y estado de carretera disponibles offline.',
    en: 'Download Samaipata zones for offline use. Interactive map and road status available without internet.',
    pt: 'Baixe as zonas de Samaipata para uso offline. Mapa interativo e estado da estrada disponíveis sem internet.',
  };
  const title = titles[locale] || titles.es;
  const description = descriptions[locale] || descriptions.es;
  const languages: Record<string, string> = {};
  ['es', 'en', 'pt'].forEach((lang) => { languages[lang] = `${siteUrl}/${lang}/offline`; });

  return {
    title,
    description,
    openGraph: { title, description, url: `${siteUrl}/${locale}/offline`, type: 'website', siteName: 'Samaipata Turismo', images: [{ url: `${siteUrl}/images/og-default.jpg`, width: 1200, height: 630, alt: title }] },
    twitter: { card: 'summary_large_image', title, description, images: [`${siteUrl}/images/og-default.jpg`] },
    alternates: { canonical: `${siteUrl}/${locale}/offline`, languages },
  };
}

export default function OfflineLayout({ children }: { children: React.ReactNode }) {
  return <>{children}</>;
}
