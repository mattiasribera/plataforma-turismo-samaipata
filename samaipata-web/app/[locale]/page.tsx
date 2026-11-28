import { AtractivoTuristico, ServicioTuristico } from '@/types';
import { HomeClient } from '@/components/shared/HomeClient';
import BentoGrid from '@/components/shared/BentoGrid';
import { fetchApi } from '@/lib/api-client';
import { Metadata } from 'next';
import { cookies } from 'next/headers';

// Dynamic — depende de API externa, no se genera estáticamente
export const dynamic = 'force-dynamic';

// Workaround para bug Next.js #48153: sin esto, el prerendering del layout
// ignora force-dynamic y el config del hero queda vacío en el HTML
export function generateStaticParams() {
  return [];
}

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }): Promise<Metadata> {
  const { locale } = await params;
  const titles: Record<string, string> = {
    es: 'Descubre Samaipata | Turismo Sostenible en Bolivia',
    en: 'Discover Samaipata | Sustainable Tourism in Bolivia',
    pt: 'Descubra Samaipata | Turismo Sustentável na Bolívia',
  };
  const descriptions: Record<string, string> = {
    es: 'Explora el Fuerte de Samaipata, cascadas cristalinas, bosques nubosos y la hospitalidad valluna. Tu próxima aventura en Santa Cruz, Bolivia.',
    en: 'Explore the Fuerte de Samaipata, crystal waterfalls, cloud forests and valley hospitality. Your next adventure in Santa Cruz, Bolivia.',
    pt: 'Explore o Fuerte de Samaipata, cachoeiras cristalinas, florestas nebulosas e hospitalidade do vale. Sua próxima aventura em Santa Cruz, Bolívia.',
  };

  const title = titles[locale] || titles.es;
  const description = descriptions[locale] || descriptions.es;

  const languages: Record<string, string> = {};
  ['es', 'en', 'pt'].forEach((lang) => {
    languages[lang] = `${siteUrl}/${lang}`;
  });

  return {
    title,
    description,
    openGraph: {
      title,
      description,
      url: `${siteUrl}/${locale}`,
      type: 'website',
      locale: locale === 'es' ? 'es_BO' : locale === 'en' ? 'en_US' : 'pt_BR',
      siteName: 'Samaipata Turismo',
      images: [{
        url: `${siteUrl}/images/og-default.jpg`,
        width: 1200,
        height: 630,
        alt: 'Descubre Samaipata',
      }],
    },
    twitter: {
      card: 'summary_large_image',
      title,
      description,
      images: [`${siteUrl}/images/og-default.jpg`],
    },
    alternates: {
      canonical: `${siteUrl}/${locale}`,
      languages,
    },
  };
}

export default async function Home() {
  cookies();
  const apiUrl = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL;

  let atractivos: AtractivoTuristico[] = [];
  let servicios: ServicioTuristico[] = [];
  let heroImage1 = '';
  let heroImage2 = '';
  let heroImage3 = '';

  try {
    const axios = (await import('axios')).default;
    const NGROK_HEADERS = { "ngrok-skip-browser-warning": "69420" };
    const [atRes, serRes, configRes] = await Promise.all([
      axios.get(`${apiUrl}/atractivos?pageSize=12`, { headers: NGROK_HEADERS }),
      axios.get(`${apiUrl}/servicios?pageSize=4`, { headers: NGROK_HEADERS }),
      axios.get(`${apiUrl}/v1/config`, { headers: NGROK_HEADERS })
    ]);

    atractivos = atRes.data?.items || atRes.data || [];
    servicios = serRes.data?.items || serRes.data || [];
    heroImage1 = configRes.data?.heroImage1Url || '';
    heroImage2 = configRes.data?.heroImage2Url || '';
    heroImage3 = configRes.data?.heroImage3Url || '';
  } catch (err) {
    console.error('[Home] Config fetch failed:', err instanceof Error ? err.message : err);
  }

  return (
    <HomeClient 
      atractivos={atractivos} 
      servicios={servicios}
      heroImage1={heroImage1}
      heroImage2={heroImage2}
      heroImage3={heroImage3}
    >
      <BentoGrid />
    </HomeClient>
  );
}
