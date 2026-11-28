import { Metadata } from 'next';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }): Promise<Metadata> {
  const { locale } = await params;
  const titles: Record<string, string> = {
    es: 'Mi Viaje | Samaipata Turismo',
    en: 'My Trip | Samaipata Tourism',
    pt: 'Minha Viagem | Samaipata Turismo',
  };
  const descriptions: Record<string, string> = {
    es: 'Planifica tu viaje a Samaipata. Organiza tu itinerario y calcula tiempos de viaje.',
    en: 'Plan your trip to Samaipata. Organize your itinerary and calculate travel times.',
    pt: 'Planeje sua viagem a Samaipata. Organize seu itinerário e calcule tempos de viagem.',
  };
  const title = titles[locale] || titles.es;
  const description = descriptions[locale] || descriptions.es;
  const languages: Record<string, string> = {};
  ['es', 'en', 'pt'].forEach((lang) => { languages[lang] = `${siteUrl}/${lang}/mi-viaje`; });

  return {
    title,
    description,
    openGraph: { title, description, url: `${siteUrl}/${locale}/mi-viaje`, type: 'website', siteName: 'Samaipata Turismo', images: [{ url: `${siteUrl}/images/og-default.jpg`, width: 1200, height: 630, alt: title }] },
    twitter: { card: 'summary_large_image', title, description, images: [`${siteUrl}/images/og-default.jpg`] },
    alternates: { canonical: `${siteUrl}/${locale}/mi-viaje`, languages },
  };
}

export default function MiViajeLayout({ children }: { children: React.ReactNode }) {
  return <>{children}</>;
}
