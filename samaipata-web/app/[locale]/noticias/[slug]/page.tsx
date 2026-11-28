import { Metadata } from 'next';
import { notFound } from 'next/navigation';
import { getNoticiaBySlug } from '@/lib/api/noticias';
import SafeImage from '@/components/ui/SafeImage';
import Link from 'next/link';
import { Calendar, ArrowLeft } from 'lucide-react';
import { sanitizeHtml } from '@/lib/server-sanitize';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

export async function generateMetadata({ params }: { params: Promise<{ slug: string }> }): Promise<Metadata> {
  const { slug } = await params;
  const noticia = await getNoticiaBySlug(slug);

  if (!noticia) {
    return { title: 'Noticia no encontrada', description: 'La noticia que buscas no existe o ha sido movida.' };
  }

  // The locale layout's title template appends the site name; OG/Twitter titles get it explicitly.
  const title = noticia.titulo;
  const socialTitle = `${noticia.titulo} | Samaipata Turismo`;
  const description = noticia.resumen?.replace(/<[^>]+>/g, '').substring(0, 160) || `Lee sobre ${noticia.titulo} en Samaipata.`;
  const imgSrc = noticia.imagenPrincipalUrl?.includes('res.cloudinary.com')
    ? noticia.imagenPrincipalUrl.replace('/upload/', '/upload/w_1200,h_630,c_fill,q_auto,f_auto/')
    : (noticia.imagenPrincipalUrl || `${siteUrl}/images/og-default.jpg`);
  const pageUrl = `${siteUrl}/noticias/${slug}`;

  const languages: Record<string, string> = {};
  ['es', 'en', 'pt'].forEach((lang) => { languages[lang] = `${siteUrl}/${lang}/noticias/${slug}`; });

  return {
    title,
    description,
    openGraph: {
      title: socialTitle,
      description,
      url: pageUrl,
      type: 'article',
      siteName: 'Samaipata Turismo',
      images: [{ url: imgSrc, width: 1200, height: 630, alt: noticia.titulo }],
      publishedTime: noticia.createdAt,
      ...(noticia.fechaEvento ? { article: { publishedTime: noticia.createdAt, modifiedTime: noticia.updatedAt || undefined, tag: 'evento' } } : {}),
    },
    twitter: { card: 'summary_large_image', title: socialTitle, description, images: [imgSrc] },
    alternates: { canonical: pageUrl, languages },
  };
}

export default async function NoticiaDetailPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = await params;
  const noticia = await getNoticiaBySlug(slug);

  if (!noticia) notFound();

  const jsonLd = {
    '@context': 'https://schema.org',
    '@type': noticia.fechaEvento ? 'Event' : 'NewsArticle',
    ...(noticia.fechaEvento
      ? { name: noticia.titulo, startDate: noticia.fechaEvento, eventStatus: 'https://schema.org/EventScheduled' }
      : {
          headline: noticia.titulo,
          datePublished: noticia.createdAt,
          dateModified: noticia.updatedAt || noticia.createdAt,
          author: { '@type': 'Organization', name: 'Samaipata Turismo' },
        }),
    description: noticia.resumen?.replace(/<[^>]+>/g, '') || noticia.titulo,
    image: noticia.imagenPrincipalUrl || `${siteUrl}/images/og-default.jpg`,
    url: `${siteUrl}/noticias/${slug}`,
    publisher: { '@type': 'Organization', name: 'Samaipata Turismo' },
    mainEntityOfPage: { '@type': 'WebPage', '@id': `${siteUrl}/noticias/${slug}` },
  };

  return (
    <div className="min-h-screen bg-white dark:bg-black text-stone-900 dark:text-white selection:bg-amber-500/20">
      <script type="application/ld+json" dangerouslySetInnerHTML={{ __html: JSON.stringify(jsonLd) }} />

      <div className="relative w-full h-[50vh] min-h-[400px]">
        <SafeImage
          src={noticia.imagenPrincipalUrl}
          alt={noticia.titulo}
          fallbackSeed={`noticia-${noticia.id}`}
          fill
          className="object-cover"
          priority
        />
        <div className="absolute inset-0 bg-black/40" />
        <div className="absolute inset-0 flex items-center justify-center">
          <div className="text-center px-4 max-w-3xl">
            {noticia.fechaEvento && (
              <div className="inline-flex items-center gap-2 px-4 py-1.5 rounded-full bg-amber-500/20 backdrop-blur-sm text-amber-300 text-xs font-black uppercase tracking-widest mb-4 border border-amber-400/30">
                <Calendar className="w-3.5 h-3.5" />
                {new Date(noticia.fechaEvento).toLocaleDateString('es-BO', { day: 'numeric', month: 'long', year: 'numeric' })}
              </div>
            )}
            <h1 className="text-4xl md:text-5xl lg:text-6xl font-bold text-white drop-shadow-lg leading-tight">
              {noticia.titulo}
            </h1>
            <p className="mt-4 text-sm text-white/60 font-medium">
              {new Date(noticia.createdAt).toLocaleDateString('es-BO', { day: 'numeric', month: 'long', year: 'numeric' })}
            </p>
          </div>
        </div>
      </div>

      <div className="max-w-3xl mx-auto px-6 py-12">
        <Link
          href="/noticias"
          className="inline-flex items-center gap-2 text-sm font-bold text-stone-500 dark:text-white/40 hover:text-amber-600 dark:hover:text-amber-400 transition-colors mb-10"
        >
          <ArrowLeft className="w-4 h-4" />
          Volver a Noticias
        </Link>

        {noticia.resumen && (
          <p className="text-lg md:text-xl font-serif italic text-stone-600 dark:text-white/50 leading-relaxed mb-8 border-l-4 border-amber-500/50 pl-6">
            {noticia.resumen}
          </p>
        )}

        <div
          className="prose prose-stone dark:prose-invert prose-lg max-w-none prose-p:text-stone-600 dark:prose-p:text-white/50 prose-p:font-medium prose-p:leading-[1.8] prose-a:text-amber-600 prose-img:rounded-2xl prose-img:shadow-lg prose-headings:font-black prose-headings:text-stone-900 dark:prose-headings:text-white prose-blockquote:border-amber-500 prose-blockquote:text-stone-500 dark:prose-blockquote:text-white/40"
          dangerouslySetInnerHTML={{ __html: sanitizeHtml(noticia.contenidoHtml || '<p>Contenido no disponible.</p>') }}
        />
      </div>

      <section className="bg-stone-900 py-24 md:py-32">
        <div className="max-w-[1800px] mx-auto px-6 md:px-16 text-center">
          <div className="space-y-8">
            <h2 className="font-black uppercase tracking-tighter text-white leading-[0.9] text-5xl">
              Más noticias<br />
              <span className="text-amber-400">de Samaipata</span>
            </h2>
            <Link
              href="/noticias"
              className="inline-flex items-center gap-4 bg-white text-black px-10 py-5 rounded-full font-black text-xs uppercase tracking-widest hover:bg-amber-400 transition-all"
            >
              Ver Todas las Noticias ↗
            </Link>
          </div>
        </div>
      </section>
    </div>
  );
}
