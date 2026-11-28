import { Metadata } from 'next';
import { logger } from '@/lib/logger';
import { notFound } from 'next/navigation';
import SafeImage from '@/components/ui/SafeImage';
import { AtractivoTuristico } from '@/types';
import { getAtractivoOgImage, getTwitterOgImage } from '@/lib/opengraph';
import { fetchApi } from '@/lib/api-client';
import AtractivoInteractive from '@/components/shared/AtractivoInteractive';
import ReviewsSection from '@/components/catalog/ReviewsSection';
import { sanitizeHtml } from '@/lib/server-sanitize';
import Link from 'next/link';
import { buildWhatsAppLink } from '@/lib/whatsapp';
import { AtractivoCard } from '@/components/shared/AtractivoCard';

const apiUrl = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL;
const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

async function getAtractivo(slug: string): Promise<AtractivoTuristico | null> {
    const url = `${apiUrl}/atractivos/slug/${slug}`;
    try {
        const response = await fetchApi(url, { next: { revalidate: 60 } });
        if (!response.ok) {
            const body = await response.text().catch(() => 'N/A');
            logger.error(`[SSR] GET ${url} → ${response.status}: ${body.substring(0, 200)}`);
            return null;
        }
        const data = await response.json();
        return data.data || data;
    } catch (e) {
        logger.error(`[SSR] GET ${url} → NETWORK ERROR:`, (e as Error).message);
        return null;
    }
}

async function getRelatedAtractivos(id: string): Promise<AtractivoTuristico[]> {
    try {
        const url = `${apiUrl}/atractivos/${id}/relacionados?take=4&radioKm=20`;
        const response = await fetchApi(url, { next: { revalidate: 60 } });
        if (!response.ok) return [];
        return await response.json();
    } catch {
        return [];
    }
}

export async function generateMetadata({ params }: { params: Promise<{ slug: string }> }): Promise<Metadata> {
    const { slug } = await params;
    const atractivo = await getAtractivo(slug);

    if (!atractivo) {
        return {
            title: 'Atractivo no encontrado',
            description: 'El lugar que buscas no existe o ha sido movido.',
        };
    }

    // The locale layout's title template appends the site name; OG/Twitter titles get it explicitly.
    const title = atractivo.nombre;
    const socialTitle = `${atractivo.nombre} | Samaipata Turismo`;
    const description = atractivo.descripcionLarga?.replace(/<[^>]+>/g, '').substring(0, 160) || atractivo.descripcion?.substring(0, 160) || `Visita ${atractivo.nombre} en Samaipata.`;
    const imgSrc = getAtractivoOgImage(atractivo);
    const pageUrl = `${siteUrl}/atractivos/${slug}`;

    const languages: Record<string, string> = {};
    ['es', 'en', 'pt'].forEach((lang) => {
        languages[lang] = `${siteUrl}/${lang}/atractivos/${slug}`;
    });

    return {
        title,
        description,
        openGraph: {
            title: socialTitle,
            description,
            url: pageUrl,
            type: 'website',
            images: [{
                url: imgSrc,
                width: 1200,
                height: 630,
                alt: atractivo.nombre
            }],
        },
        twitter: {
            card: 'summary_large_image',
            title: socialTitle,
            description,
            images: [getTwitterOgImage(imgSrc)],
        },
        alternates: {
            canonical: pageUrl,
            languages,
        }
    };
}

export default async function AtractivoDetailPage({ params }: { params: Promise<{ locale: string; slug: string }> }) {
    const { locale, slug } = await params;
    const atractivo = await getAtractivo(slug);

    if (!atractivo) {
        notFound();
    }

    const relatedAtractivos = await getRelatedAtractivos(atractivo.id);

    const galeria = Array.isArray(atractivo.galeria) ? atractivo.galeria : [];
    const imgSrc = galeria[0] || atractivo.imagenUrl || `${siteUrl}/images/og-default.jpg`;
    const whatsappLink = buildWhatsAppLink(
        atractivo.whatsApp,
        `Hola, quisiera más información sobre: ${atractivo.nombre}.`
    );

    const jsonLd = {
        "@context": "https://schema.org",
        "@type": "TouristDestination",
        "name": atractivo.nombre,
        "description": atractivo.descripcion?.replace(/<[^>]+>/g, ''),
        "url": `${siteUrl}/atractivos/${slug}`,
        "image": imgSrc,
        ...(atractivo.latitud && atractivo.longitud ? {
            "geo": {
                "@type": "GeoCoordinates",
                "latitude": atractivo.latitud,
                "longitude": atractivo.longitud
            }
        } : {}),
        "address": {
            "@type": "PostalAddress",
            "addressLocality": atractivo.ubicacion?.nombre || "Samaipata",
            "addressCountry": "BO"
        },
        "identifier": atractivo.id,
    };

    return (
        <div className="min-h-screen bg-white dark:bg-black text-stone-900 dark:text-white selection:bg-amber-500/20">

            {/* ── JSON-LD (SEO) ──────────────────────────────── */}
            <script
                type="application/ld+json"
                dangerouslySetInnerHTML={{ __html: JSON.stringify(jsonLd) }}
            />

            {/* ══════════════════════════════════════════════════
                HERO WRAPPER — Full width image with title overlay
                ══════════════════════════════════════════════════ */}
            <div className="relative w-full h-[50vh] min-h-[400px]">
                <SafeImage
                    src={imgSrc}
                    alt={atractivo.nombre}
                    fill
                    className="object-cover"
                    priority
                />
                <div className="absolute inset-0 bg-black/40" />
                <div className="absolute inset-0 flex items-center justify-center">
                    <h1 className="text-4xl md:text-5xl lg:text-6xl font-bold text-white text-center px-4 drop-shadow-lg">
                        {atractivo.nombre}
                    </h1>
                </div>
            </div>

            {/* ══════════════════════════════════════════════════
                CONTENT GRID — 2:1 layout (lg:col-span-2 : lg:col-span-1)
                ══════════════════════════════════════════════════ */}
            <div className="container mx-auto px-4 py-12 max-w-7xl">
                <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">
                    {/* LEFT COLUMN — Text content (span 2) */}
                    <div className="lg:col-span-2 space-y-6 text-gray-800 leading-relaxed">

{/* ── INTERACTIVE ISLANDS ───────────────────────── */}
                        <AtractivoInteractive
                            atractivo={{
                                id: atractivo.id,
                                nombre: atractivo.nombre,
                                slug: atractivo.slug,
                                latitud: atractivo.latitud,
                                longitud: atractivo.longitud,
                                whatsApp: atractivo.whatsApp,
                                galeria,
                            }}
                            locale={locale}
                            siteUrl={siteUrl}
                            imagenUrl={atractivo.imagenUrl}
                        />

                        {/* Description Section */}
                        <section className="space-y-4">
                            <div className="flex items-center gap-4 text-amber-600 dark:text-amber-400">
                                <div className="w-12 h-[2px] bg-current" />
                                <span className="font-black uppercase tracking-[0.3em] text-[10px]">Sobre este lugar</span>
                            </div>
                            <div
                                className="prose prose-stone dark:prose-invert prose-lg max-w-none prose-p:text-stone-600 dark:prose-p:text-white/50 prose-p:font-medium prose-p:leading-[1.8] prose-a:text-amber-600"
                                dangerouslySetInnerHTML={{ __html: sanitizeHtml(atractivo.descripcionLarga || atractivo.descripcion || '<p>Un lugar excepcional en el corazón de los valles cruceños.</p>') }}
                            />
                        </section>

                        {/* Info Grid */}
                        <section className="space-y-4">
                            <div className="flex items-center gap-4 text-amber-600 dark:text-amber-400">
                                <div className="w-12 h-[2px] bg-current" />
                                <span className="font-black uppercase tracking-[0.3em] text-[10px]">Información</span>
                            </div>
                            <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                                {[
                                    { label: 'Altitud', val: atractivo.altitudMetros ? `${atractivo.altitudMetros}m` : 'N/A' },
                                    { label: 'Mejor Época', val: atractivo.mejorEpoca || 'Todo el año' },
                                    { label: 'Ingreso', val: atractivo.rangoPrecio || (atractivo.precioAproximado ? `${atractivo.precioAproximado} ${atractivo.moneda}` : 'Gratis') },
                                    { label: 'Tiempo', val: atractivo.tiempoVisitaMinutos ? `${atractivo.tiempoVisitaMinutos} min` : 'Variable' }
                                ].map((stat, i) => (
                                    <div key={i} className="flex items-center gap-3 p-4 bg-stone-50 dark:bg-white/3 rounded-2xl">
                                        <div className="w-10 h-10 bg-white dark:bg-white/5 rounded-xl flex items-center justify-center shrink-0">
                                            <span className="text-lg">{i === 0 ? '⛰️' : i === 1 ? '☀️' : i === 2 ? '🎫' : '🧭'}</span>
                                        </div>
                                        <div>
                                            <p className="text-xs font-bold text-stone-500 dark:text-white/40 uppercase tracking-wider">{stat.label}</p>
                                            <p className="text-sm font-bold text-stone-700 dark:text-white">{stat.val}</p>
                                        </div>
                                    </div>
                                ))}
                            </div>
                        </section>

                        {/* Requires guide */}
                        {atractivo.requiereGuia && (
                            <div className="flex items-center gap-5 p-6 bg-amber-50 dark:bg-amber-500/5 rounded-3xl">
                                <div className="w-14 h-14 bg-amber-100 dark:bg-amber-500/10 rounded-2xl flex items-center justify-center shrink-0">
                                    <span className="text-2xl">👥</span>
                                </div>
                                <div>
                                    <span className="text-[10px] font-black text-amber-600 dark:text-amber-400 uppercase tracking-widest">Acceso</span>
                                    <p className="text-stone-800 dark:text-white font-bold text-lg">Requiere Guía Autorizado</p>
                                </div>
                            </div>
                        )}

                        {/* Reviews — async Server Component, rendered here (not inside the client island) */}
                        <section className="pt-12 border-t border-stone-200 dark:border-white/5">
                            <ReviewsSection atractivoId={atractivo.id} />
                        </section>
                    </div>

                    {/* RIGHT COLUMN — Sidebar (span 1) */}
                    <div className="lg:col-span-1 space-y-6">
                        {/* Price Badge - Card Style */}
                        <div className="bg-white dark:bg-stone-900 rounded-2xl p-6 shadow-sm border border-gray-100 dark:border-stone-800">
                            <div className="flex items-center gap-3 mb-2">
                                <span className="text-2xl">🎫</span>
                                <span className="text-xs font-bold text-emerald-600 dark:text-emerald-400 uppercase tracking-wider">Precio</span>
                            </div>
                            <p className="text-2xl font-bold text-gray-900 dark:text-white">
                                {atractivo.rangoPrecio || (atractivo.precioAproximado ? `${atractivo.precioAproximado} ${atractivo.moneda}` : 'Gratis')}
                            </p>
                        </div>

                        {/* Schedule Badge - Card Style */}
                        {atractivo.horarioApertura && (
                            <div className="bg-white dark:bg-stone-900 rounded-2xl p-6 shadow-sm border border-gray-100 dark:border-stone-800">
                                <div className="flex items-center gap-3 mb-2">
                                    <span className="text-2xl">🕐</span>
                                    <span className="text-xs font-bold text-blue-600 dark:text-blue-400 uppercase tracking-wider">Horario</span>
                                </div>
                                <p className="text-lg font-bold text-gray-900 dark:text-white">
                                    {atractivo.horarioApertura}
                                    {atractivo.horarioCierre && ` - ${atractivo.horarioCierre}`}
                                </p>
                            </div>
                        )}

                        {/* WhatsApp CTA Button - only when a real number is assigned */}
                        {whatsappLink && (
                            <a
                                href={whatsappLink}
                                target="_blank"
                                rel="noopener noreferrer"
                                className="flex items-center justify-center gap-3 bg-green-500 hover:bg-green-600 text-white font-bold py-3 px-6 rounded-full shadow-md transition-all duration-200 text-center"
                            >
                                <span>💬</span>
                                <span>Reservar Ahora</span>
                            </a>
                        )}

                        {/* Back to list */}
                        <Link
                            href="/atractivos"
                            className="flex items-center justify-center gap-2 bg-gray-100 dark:bg-stone-800 text-gray-700 dark:text-stone-300 px-6 py-3 rounded-xl font-bold transition-all duration-200 w-full hover:bg-gray-200 dark:hover:bg-stone-700"
                        >
                            <span>←</span>
                            <span>Ver Todos</span>
                        </Link>
                    </div>
                </div>
            </div>

            {/* ══════════════════════════════════════════════════
                CERCA DE AQUÍ — Related content
                ══════════════════════════════════════════════════ */}
            {relatedAtractivos.length > 0 && (
                <section className="py-24 md:py-32 px-6 md:px-16 max-w-[1800px] mx-auto">
                    <div className="flex items-center gap-4 text-amber-600 dark:text-amber-400 mb-10">
                        <div className="w-8 h-[2px] bg-current" />
                        <span className="font-black uppercase tracking-[0.3em] text-[10px]">Cerca de aquí</span>
                    </div>
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
                        {relatedAtractivos.map((item) => (
                            <AtractivoCard key={item.id} atractivo={item} />
                        ))}
                    </div>
                </section>
            )}

            {/* ══════════════════════════════════════════════════
                CTA FOOTER — "Descubre más lugares mágicos"
                ══════════════════════════════════════════════════ */}
            <section className="bg-stone-900  py-24 md:py-32">
                <div className="max-w-[1800px] mx-auto px-6 md:px-16 text-center">
                    <div className="space-y-8">
                        <h2
                            className="font-black uppercase tracking-tighter text-white leading-[0.9] text-5xl"
                        >
                            Descubre más<br />
                            <span className="text-emerald-500">lugares mágicos</span>
                        </h2>
                        <Link
                            href="/atractivos"
                            className="inline-flex items-center gap-4 bg-white text-black px-10 py-5 rounded-full font-black text-xs uppercase tracking-widest hover:bg-emerald-400 transition-all"
                        >
                            Explorar Atractivos ↗
                        </Link>
                    </div>
                </div>
            </section>
        </div>
    );
}