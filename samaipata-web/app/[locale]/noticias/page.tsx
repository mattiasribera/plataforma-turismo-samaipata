import { Metadata } from 'next';
import { getNoticias } from '@/lib/api/noticias';
import SafeImage from '@/components/ui/SafeImage';
import Link from 'next/link';
import { Newspaper, Calendar, ArrowRight, ChevronLeft, ChevronRight } from 'lucide-react';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }): Promise<Metadata> {
  const { locale } = await params;
  const titles: Record<string, string> = {
    es: 'Noticias de Samaipata',
    en: 'Samaipata News',
    pt: 'Notícias de Samaipata',
  };
  const descriptions: Record<string, string> = {
    es: 'Mantente informado sobre las últimas noticias, eventos y novedades del municipio de Samaipata, Santa Cruz, Bolivia.',
    en: 'Stay informed about the latest news, events and updates from the municipality of Samaipata, Santa Cruz, Bolivia.',
    pt: 'Fique informado sobre as últimas notícias, eventos e novidades do município de Samaipata, Santa Cruz, Bolívia.',
  };
  const title = titles[locale] || titles.es;
  const description = descriptions[locale] || descriptions.es;
  const languages: Record<string, string> = {};
  ['es', 'en', 'pt'].forEach((lang) => { languages[lang] = `${siteUrl}/${lang}/noticias`; });

  return {
    title,
    description,
    openGraph: { title, description, url: `${siteUrl}/${locale}/noticias`, type: 'website', siteName: 'Samaipata Turismo', images: [{ url: `${siteUrl}/images/og-default.jpg`, width: 1200, height: 630, alt: title }] },
    twitter: { card: 'summary_large_image', title, description, images: [`${siteUrl}/images/og-default.jpg`] },
    alternates: { canonical: `${siteUrl}/${locale}/noticias`, languages },
  };
}

export default async function NoticiasPage({
  searchParams,
}: {
  searchParams: Promise<{ page?: string }>
}) {
  const { page: pageStr } = await searchParams;
  const page = parseInt(pageStr || '1');
  const { items, metadata } = await getNoticias(page, 12);

  return (
    <div className="min-h-screen bg-white dark:bg-black text-stone-900 dark:text-white selection:bg-amber-500/20">

      <section className="pt-40 md:pt-52 pb-12 md:pb-20 px-6 md:px-16">
        <div className="max-w-[1800px] mx-auto">
          <h1 className="font-black uppercase tracking-tighter leading-[0.85] text-stone-900 dark:text-white text-massive">
            Noticias
          </h1>
          <p className="mt-4 text-lg md:text-3xl font-serif italic text-amber-600 dark:text-amber-400 leading-relaxed">
            Samaipata al día.
          </p>
          <p className="mt-4 text-base md:text-lg text-stone-400 dark:text-white/35 font-medium max-w-2xl leading-relaxed">
            Mantente informado sobre eventos, novedades y todo lo que acontece en nuestro municipio.
          </p>
        </div>
      </section>

      <section className="px-6 md:px-16 pb-32">
        <div className="max-w-[1800px] mx-auto">
          {items.length > 0 ? (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-x-8 gap-y-14">
              {items.map((noticia) => (
                <Link key={noticia.id} href={`/noticias/${noticia.slug}`} className="group block">
                  <div className="relative aspect-[16/10] w-full rounded-2xl overflow-hidden mb-5 bg-stone-100 dark:bg-white/5">
                    <SafeImage
                      src={noticia.imagenPrincipalUrl}
                      alt={noticia.titulo}
                      fallbackSeed={`noticia-${noticia.id}`}
                      fill
                      className="object-cover transition-transform duration-[1.2s] ease-out group-hover:scale-105"
                    />
                    <div className="absolute inset-0 bg-black/0 group-hover:bg-black/10 transition-colors duration-500" />
                    <div className="absolute top-4 right-4 opacity-0 group-hover:opacity-100 translate-y-2 group-hover:translate-y-0 transition-all duration-300">
                      <div className="w-10 h-10 bg-white dark:bg-black rounded-full flex items-center justify-center shadow-lg">
                        <ArrowRight className="w-4 h-4 text-stone-900 dark:text-white" />
                      </div>
                    </div>
                    {noticia.fechaEvento && (
                      <div className="absolute top-4 left-4">
                        <span className="text-[10px] font-black font-mono bg-amber-500 text-white px-3 py-1.5 rounded-full shadow-md flex items-center gap-1.5">
                          <Calendar className="w-3 h-3" />
                          {new Date(noticia.fechaEvento).toLocaleDateString('es-BO', { day: 'numeric', month: 'short', year: 'numeric' })}
                        </span>
                      </div>
                    )}
                  </div>
                  <div className="space-y-2 px-1">
                    <p className="text-[10px] font-black uppercase tracking-widest text-stone-400 dark:text-white/30">
                      {new Date(noticia.createdAt).toLocaleDateString('es-BO', { day: 'numeric', month: 'long', year: 'numeric' })}
                    </p>
                    <h2 className="text-xl font-black text-stone-900 dark:text-white tracking-tight leading-tight group-hover:text-amber-700 dark:group-hover:text-amber-400 transition-colors line-clamp-2">
                      {noticia.titulo}
                    </h2>
                    {noticia.resumen && (
                      <p className="text-sm text-stone-500 dark:text-white/40 font-medium leading-relaxed line-clamp-2">
                        {noticia.resumen}
                      </p>
                    )}
                  </div>
                </Link>
              ))}
            </div>
          ) : (
            <div className="text-center py-40">
              <Newspaper className="mx-auto w-16 h-16 mb-6 text-stone-200 dark:text-white/5" />
              <p className="text-2xl font-black text-stone-300 dark:text-white/15 uppercase tracking-tight">
                No hay noticias disponibles
              </p>
              <p className="text-sm text-stone-400 dark:text-white/30 mt-2">Vuelve pronto para conocer las novedades de Samaipata</p>
            </div>
          )}

          {metadata.totalPages > 1 && (
            <nav className="flex justify-center mt-16">
              <div className="inline-flex items-center gap-2 p-2 bg-stone-100/80 dark:bg-white/5 backdrop-blur-xl border border-stone-200 dark:border-white/10 rounded-full">
                {metadata.hasPrevious && (
                  <Link
                    href={`?page=${metadata.currentPage - 1}`}
                    className="p-2.5 rounded-full text-stone-400 hover:text-amber-600 hover:bg-amber-50 dark:hover:bg-amber-500/10 transition-all"
                  >
                    <ChevronLeft className="w-5 h-5" />
                  </Link>
                )}
                <div className="flex items-center gap-1 px-2">
                  {Array.from({ length: metadata.totalPages }, (_, i) => i + 1).map((p) => (
                    <Link
                      key={p}
                      href={`?page=${p}`}
                      className={`w-10 h-10 rounded-full text-xs font-black flex items-center justify-center transition-all duration-300 ${
                        metadata.currentPage === p
                          ? 'bg-stone-900 dark:bg-white text-white dark:text-black shadow-lg'
                          : 'text-stone-400 dark:text-white/30 hover:bg-stone-100 dark:hover:bg-white/5 hover:text-stone-700 dark:hover:text-white/60'
                      }`}
                    >
                      {p}
                    </Link>
                  ))}
                </div>
                {metadata.hasNext && (
                  <Link
                    href={`?page=${metadata.currentPage + 1}`}
                    className="p-2.5 rounded-full text-stone-400 hover:text-amber-600 hover:bg-amber-50 dark:hover:bg-amber-500/10 transition-all"
                  >
                    <ChevronRight className="w-5 h-5" />
                  </Link>
                )}
              </div>
            </nav>
          )}
        </div>
      </section>
    </div>
  );
}
