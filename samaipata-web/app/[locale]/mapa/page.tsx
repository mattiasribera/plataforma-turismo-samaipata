import { unstable_noStore } from 'next/cache';
import { Metadata } from 'next';
import { MapPageClient } from './MapPageClient';
import type { UnifiedMapMode } from './UnifiedMapClient';
import { fetchRoadGeoJSON } from '@/lib/road-geometry';

unstable_noStore();

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

interface PageProps {
  params: Promise<{ locale: string }>;
  searchParams: Promise<{ mode?: string }>;
}

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }): Promise<Metadata> {
  const { locale } = await params;
  const titles: Record<string, string> = {
    es: 'Mapa Interactivo | Explora Samaipata',
    en: 'Interactive Map | Explore Samaipata',
    pt: 'Mapa Interativo | Explore Samaipata',
  };
  const descriptions: Record<string, string> = {
    es: 'Explora todos los atractivos turísticos de Samaipata en nuestro mapa interactivo con la carretera RN7 en tiempo real.',
    en: 'Explore all tourist attractions in Samaipata on our interactive map with real-time RN7 road status.',
    pt: 'Explore todos os atrativos turísticos de Samaipata em nosso mapa interativo com status da estrada RN7 em tempo real.',
  };
  const title = titles[locale] || titles.es;
  const description = descriptions[locale] || descriptions.es;
  const languages: Record<string, string> = {};
  ['es', 'en', 'pt'].forEach((lang) => { languages[lang] = `${siteUrl}/${lang}/mapa`; });

  return {
    title,
    description,
    openGraph: { title, description, url: `${siteUrl}/${locale}/mapa`, type: 'website', siteName: 'Samaipata Turismo', images: [{ url: `${siteUrl}/images/og-default.jpg`, width: 1200, height: 630, alt: title }] },
    twitter: { card: 'summary_large_image', title, description, images: [`${siteUrl}/images/og-default.jpg`] },
    alternates: { canonical: `${siteUrl}/${locale}/mapa`, languages },
  };
}

export default async function MapPage({ searchParams }: PageProps) {
  const resolvedParams = await searchParams;
  const initialMode: UnifiedMapMode = resolvedParams?.mode === 'carretera' ? 'carretera' : 'lugares';

  // Drawn exactly as stored in the API; falls back to the bundled static copy on any failure.
  const { geoJSON: routeGeoJSON } = await fetchRoadGeoJSON(
    process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL,
  );

  return <MapPageClient routeGeoJSON={routeGeoJSON} initialMode={initialMode} />;
}
