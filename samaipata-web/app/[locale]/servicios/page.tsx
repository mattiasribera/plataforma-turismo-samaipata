import { ServicioTuristico, PagedResult } from '@/types';
import { fetchApi } from '@/lib/api-client';
import ServiciosListClient from './ServiciosListClient';
import { Metadata } from 'next';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }): Promise<Metadata> {
  const { locale } = await params;
  const titles: Record<string, string> = {
    es: 'Hospitalidad | Servicios en Samaipata',
    en: 'Hospitality | Services in Samaipata',
    pt: 'Hospitalidade | Serviços em Samaipata',
  };
  const descriptions: Record<string, string> = {
    es: 'Encuentra los mejores lugares para dormir, comer y disfrutar en Samaipata. Hospedajes boutique, gastronomía valluna y guías locales.',
    en: 'Find the best places to sleep, eat and enjoy in Samaipata. Boutique lodging, valley gastronomy and local guides.',
    pt: 'Encontre os melhores lugares para dormir, comer e aproveitar em Samaipata. Hospedagem boutique, gastronomia e guias locais.',
  };
  const title = titles[locale] || titles.es;
  const description = descriptions[locale] || descriptions.es;
  const languages: Record<string, string> = {};
  ['es', 'en', 'pt'].forEach((lang) => { languages[lang] = `${siteUrl}/${lang}/servicios`; });

  return {
    title,
    description,
    openGraph: { title, description, url: `${siteUrl}/${locale}/servicios`, type: 'website', siteName: 'Samaipata Turismo', images: [{ url: `${siteUrl}/images/og-default.jpg`, width: 1200, height: 630, alt: title }] },
    twitter: { card: 'summary_large_image', title, description, images: [`${siteUrl}/images/og-default.jpg`] },
    alternates: { canonical: `${siteUrl}/${locale}/servicios`, languages },
  };
}

async function getServicios(page: number = 1, pageSize: number = 18, search: string = '', categoria: string = ''): Promise<PagedResult<ServicioTuristico>> {
  try {
    const apiUrl = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL;
    const url = new URL(`${apiUrl}/servicios`);
    url.searchParams.set('page', page.toString());
    url.searchParams.set('pageSize', pageSize.toString());
    if (search) url.searchParams.set('search', search);
    if (categoria) url.searchParams.set('categoria', categoria);

    const res = await fetchApi(url.toString(), { next: { revalidate: 60 } });
    if (!res.ok) return { items: [], metadata: { totalCount: 0, pageSize, currentPage: 1, totalPages: 0, hasNext: false, hasPrevious: false } };
    return await res.json();
  } catch {
    return { items: [], metadata: { totalCount: 0, pageSize, currentPage: 1, totalPages: 0, hasNext: false, hasPrevious: false } };
  }
}

export default async function ServiciosPage({
  searchParams,
}: {
  searchParams: Promise<{ page?: string; search?: string; categoria?: string }>
}) {
  const { page: pageStr, search, categoria } = await searchParams;
  const page = parseInt(pageStr || '1');
  const pagedServicios = await getServicios(page, 18, search, categoria);

  return <ServiciosListClient pagedData={pagedServicios} initialCategoria={categoria} />;
}
