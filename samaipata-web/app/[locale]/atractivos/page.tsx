import { AtractivoTuristico, PagedResult } from '@/types';
import { fetchApi } from '@/lib/api-client';
import { SearchBar } from '@/components/catalog/SearchBar';
import { CategoryPills } from '@/components/catalog/CategoryPills';
import CatalogContent from '@/components/catalog/CatalogContent';
import { Suspense } from 'react';
import { MotionSection } from '@/components/shared/MotionWrapper';
import { Metadata } from 'next';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }): Promise<Metadata> {
  const { locale } = await params;
  const titles: Record<string, string> = {
    es: 'Explorar Samaipata | Atractivos Turísticos',
    en: 'Explore Samaipata | Tourist Attractions',
    pt: 'Explorar Samaipata | Atrativos Turísticos',
  };
  const descriptions: Record<string, string> = {
    es: 'Descubre los tesoros ocultos de Samaipata: ruinas ancestrales, cascadas cristalinas y bosques nubosos. Tu próxima aventura empieza aquí.',
    en: 'Discover the hidden treasures of Samaipata: ancient ruins, crystal waterfalls and cloud forests. Your next adventure starts here.',
    pt: 'Descubra os tesouros escondidos de Samaipata: ruínas ancestrais, cachoeiras cristalinas e florestas nebulosas.',
  };
  const title = titles[locale] || titles.es;
  const description = descriptions[locale] || descriptions.es;
  const languages: Record<string, string> = {};
  ['es', 'en', 'pt'].forEach((lang) => { languages[lang] = `${siteUrl}/${lang}/atractivos`; });

  return {
    title,
    description,
    openGraph: { title, description, url: `${siteUrl}/${locale}/atractivos`, type: 'website', siteName: 'Samaipata Turismo', images: [{ url: `${siteUrl}/images/og-default.jpg`, width: 1200, height: 630, alt: title }] },
    twitter: { card: 'summary_large_image', title, description, images: [`${siteUrl}/images/og-default.jpg`] },
    alternates: { canonical: `${siteUrl}/${locale}/atractivos`, languages },
  };
}

async function getAtractivos(
  page: number = 1,
  pageSize: number = 20,
  search: string = '',
  categoriaId?: string
): Promise<PagedResult<AtractivoTuristico>> {
  try {
    const apiUrl = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL;
    const url = new URL(`${apiUrl}/atractivos/paged`);
    url.searchParams.set('page', page.toString());
    url.searchParams.set('pageSize', pageSize.toString());
    if (search) url.searchParams.set('searchTerm', search);
    if (categoriaId) url.searchParams.set('categoriaId', categoriaId);

    const response = await fetchApi(url.toString(), { next: { revalidate: 60 } });
    if (!response.ok)
      return {
        items: [],
        metadata: { totalCount: 0, pageSize, currentPage: 1, totalPages: 0, hasNext: false, hasPrevious: false },
      };
    return await response.json();
  } catch {
    return {
      items: [],
      metadata: { totalCount: 0, pageSize, currentPage: 1, totalPages: 0, hasNext: false, hasPrevious: false },
    };
  }
}

export default async function AtractivosPage({
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  params,
  searchParams,
}: {
  params: Promise<{ locale: string }>;
  searchParams: Promise<{ page?: string; q?: string; categoriaId?: string }>;
}) {
  const qp = await searchParams;
  const page = parseInt(qp.page || '1');
  const search = qp.q || '';
  const categoriaId = qp.categoriaId;
  const pagedData = await getAtractivos(page, 20, search, categoriaId);

  return (
    <div className="min-h-screen bg-white dark:bg-black text-stone-900 dark:text-white selection:bg-emerald-500/30">
      {/* ============================================================
          HERO HEADER -- Massive Typography
          ============================================================ */}
      <section className="pt-40 md:pt-52 pb-8 md:pb-16 px-6 md:px-16">
        <MotionSection
          initial={{ opacity: 0, y: 60 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 1, ease: [0.16, 1, 0.3, 1] }}
          className="max-w-[1800px] mx-auto"
        >
          <h1
            className="font-black uppercase tracking-tighter leading-[0.85] text-stone-900 dark:text-white text-massive"
          >
            Explorar<br />
            <span className="text-stone-300 dark:text-white/15">Samaipata</span>
          </h1>
          <p className="mt-8 text-lg md:text-2xl text-stone-500 dark:text-white/40 font-medium max-w-2xl leading-relaxed">
            Santuario de valles y piedra ancestral. Elige tu camino.
          </p>
        </MotionSection>
      </section>

      {/* ============================================================
          FILTER BAR -- Search + Categories (Sticky)
          ============================================================ */}
      <div className="sticky top-20 z-40 px-6 md:px-16 pb-4">
        <MotionSection
          initial={{ opacity: 0, y: 20 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ delay: 0.3, duration: 0.6 }}
          className="max-w-[1800px] mx-auto flex flex-col md:flex-row items-start md:items-center justify-between gap-4"
        >
          <Suspense fallback={null}>
            <CategoryPills />
          </Suspense>

          <Suspense fallback={<div className="h-12 w-full md:w-96 bg-stone-100 dark:bg-white/5 rounded-full animate-pulse" />}>
            <SearchBar />
          </Suspense>

          <div className="hidden lg:flex items-center gap-3 text-[10px] font-black uppercase tracking-widest text-stone-400 dark:text-white/30">
            <div className="w-2 h-2 rounded-full bg-emerald-500 animate-pulse" />
            {pagedData.metadata.totalCount} destinos
          </div>
        </MotionSection>
      </div>

      {/* ============================================================
          CATALOG CONTENT (Grid/Map toggle + results + pagination)
          ============================================================ */}
      <section className="px-6 md:px-16 pb-32">
        <CatalogContent pagedData={pagedData} />
      </section>
    </div>
  );
}
