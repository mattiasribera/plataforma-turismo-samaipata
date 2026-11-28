import { Metadata } from 'next';
import { logger } from '@/lib/logger';
import { notFound } from 'next/navigation';
import SafeImage from '@/components/ui/SafeImage';
import { sanitizeHtml } from '@/lib/server-sanitize';
import { ServicioTuristico } from '@/types';
import { getServicioOgImage, getTwitterOgImage } from '@/lib/opengraph';
import ServicioInteractive from '@/components/shared/ServicioInteractive';
import { ServicioCard } from '@/components/shared/ServicioCard';
import { Link } from '@/src/i18n/navigation';
import { buildWhatsAppLink } from '@/lib/whatsapp';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';

async function getRelatedServicios(id: string): Promise<ServicioTuristico[]> {
    const apiUrl = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL;
    try {
        const url = `${apiUrl}/servicios/${id}/relacionados?take=4&radioKm=20`;
        const response = await fetch(url, { next: { revalidate: 60 } });
        if (!response.ok) return [];
        return await response.json();
    } catch {
        return [];
    }
}

async function getServicio(slug: string): Promise<ServicioTuristico | null> {
    const apiUrl = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL;
    const url = `${apiUrl}/servicios/slug/${slug}`;
    try {
        const response = await fetch(url, { next: { revalidate: 60 } });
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

export async function generateMetadata({ params }: { params: Promise<{ slug: string }> }): Promise<Metadata> {
    const { slug } = await params;
    const servicio = await getServicio(slug);

    if (!servicio) {
        return {
            title: 'Servicio no encontrado',
            description: 'El servicio que buscas no existe o ha sido movido.',
        };
    }

    // The locale layout's title template appends the site name; OG/Twitter titles get it explicitly.
    const title = servicio.nombre;
    const socialTitle = `${servicio.nombre} | Samaipata Turismo`;
    const description = servicio.descripcion?.replace(/<[^>]+>/g, '').substring(0, 160) || `Descubre ${servicio.nombre} en tu visita a Samaipata.`;
    const imgSrc = getServicioOgImage(servicio);
    const pageUrl = `${siteUrl}/servicios/${slug}`;

    const languages: Record<string, string> = {};
    ['es', 'en', 'pt'].forEach((lang) => {
        languages[lang] = `${siteUrl}/${lang}/servicios/${slug}`;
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
                alt: servicio.nombre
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

export default async function ServicioDetailPage({ params }: { params: Promise<{ locale: string; slug: string }> }) {
    const { locale, slug } = await params;
    const servicio = await getServicio(slug);

    if (!servicio) {
        notFound();
    }

    const relatedServicios = await getRelatedServicios(servicio.id);

    const galeria = Array.isArray(servicio.galeria) ? servicio.galeria : [];
    const imgSrc = galeria[0] || servicio.imagenPrincipal || `${siteUrl}/images/og-default.jpg`;

    let serviciosIncluidos: string[] = [];
    try {
        if (servicio.serviciosIncluidosJson) {
            serviciosIncluidos = JSON.parse(servicio.serviciosIncluidosJson);
        }
    } catch { logger.warn("Error loading servicio images"); }

    const price = servicio.precioDesde ? `Desde ${servicio.precioDesde} ${servicio.moneda}` : null;
    const catName = servicio.categoriaNombre || servicio.categoria?.nombre || 'Servicio';
    
    const whatsappLink = buildWhatsAppLink(
        servicio.whatsApp,
        `Hola, quisiera más información sobre: ${servicio.nombre}.`
    );

    const jsonLd = {
        "@context": "https://schema.org",
        "@type": "TouristDestination",
        "name": servicio.nombre,
        "description": servicio.descripcion?.replace(/<[^>]+>/g, ''),
        "url": `${siteUrl}/servicios/${slug}`,
        "image": imgSrc,
        ...(servicio.latitud && servicio.longitud ? {
            "geo": {
                "@type": "GeoCoordinates",
                "latitude": servicio.latitud,
                "longitude":servicio.longitud
            }
        } : {}),
        "address": {
            "@type": "PostalAddress",
            "addressLocality": servicio.direccion || "Samaipata",
            "addressCountry": "BO"
        },
        "identifier": servicio.id,
    };

    return (
        <div className="min-h-screen bg-white dark:bg-black text-stone-900 dark:text-white selection:bg-amber-500/20">

            {/* ── JSON-LD (SEO) ─────────────────────────────── */}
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
                    alt={servicio.nombre}
                    fill
                    className="object-cover"
                    priority
                />
                <div className="absolute inset-0 bg-black/40" />
                <div className="absolute inset-0 flex items-center justify-center">
                    <h1 className="text-4xl md:text-5xl lg:text-6xl font-bold text-white text-center px-4 drop-shadow-lg">
                        {servicio.nombre}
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
                        <ServicioInteractive
                            servicio={servicio}
                            locale={locale}
                            siteUrl={siteUrl}
                        />

                        {/* Description Section */}
                        <section className="space-y-4">
                            <div className="flex items-center gap-4 text-amber-600 dark:text-amber-400">
                                <div className="w-12 h-[2px] bg-current" />
                                <span className="font-black uppercase tracking-[0.3em] text-[10px]">Sobre este lugar</span>
                            </div>
                            <div
                                className="prose prose-stone dark:prose-invert prose-lg max-w-none prose-p:text-stone-600 dark:prose-p:text-white/50 prose-p:font-medium prose-p:leading-[1.8] prose-a:text-amber-600"
                                dangerouslySetInnerHTML={{ __html: sanitizeHtml(servicio.descripcion || '<p>Un lugar excepcional en el corazón de los valles cruceños.</p>') }}
                            />
                        </section>

                        {/* Included services list */}
                        {serviciosIncluidos.length > 0 && (
                            <section className="space-y-4">
                                <div className="flex items-center gap-4 text-amber-600 dark:text-amber-400">
                                    <div className="w-12 h-[2px] bg-current" />
                                    <span className="font-black uppercase tracking-[0.3em] text-[10px]">Experiencias Incluidas</span>
                                </div>
                                <div className="grid grid-cols-2 md:grid-cols-3 gap-4">
                                    {serviciosIncluidos.map((item, i) => (
                                        <div key={i} className="flex items-center gap-3 p-4 bg-white dark:bg-stone-900 rounded-2xl shadow-sm border border-gray-100 dark:border-stone-800">
                                            <div className="w-10 h-10 bg-gray-50 dark:bg-stone-800 rounded-xl flex items-center justify-center shrink-0">
                                                <span className="text-lg">⭐</span>
                                            </div>
                                            <span className="text-sm font-bold text-gray-700 dark:text-white/70 uppercase tracking-wider">{item}</span>
                                        </div>
                                    ))}
                                </div>
                            </section>
                        )}

                        {/* Vegan option */}
                        {servicio.opcionesVeganas && (
                            <div className="flex items-center gap-5 p-6 bg-emerald-50 dark:bg-emerald-500/5 rounded-3xl">
                                <div className="w-14 h-14 bg-emerald-100 dark:bg-emerald-500/10 rounded-2xl flex items-center justify-center shrink-0">
                                    <span className="text-2xl">🌿</span>
                                </div>
                                <div>
                                    <span className="text-[10px] font-black text-emerald-600 dark:text-emerald-400 uppercase tracking-widest">Menú Especial</span>
                                    <p className="text-stone-800 dark:text-white font-bold text-lg">Opciones Veganas Disponibles</p>
                                </div>
                            </div>
                        )}
                    </div>

                    {/* RIGHT COLUMN — Sidebar (span 1) */}
                    <div className="lg:col-span-1 space-y-6">
                        {/* Price Badge - Card Style */}
                        {price && (
                            <div className="bg-white dark:bg-stone-900 rounded-2xl p-6 shadow-sm border border-gray-100 dark:border-stone-800">
                                <div className="flex items-center gap-3 mb-2">
                                    <span className="text-2xl">💰</span>
                                    <span className="text-xs font-bold text-emerald-600 dark:text-emerald-400 uppercase tracking-wider">Precio</span>
                                </div>
                                <p className="text-2xl font-bold text-gray-900 dark:text-white">
                                    {price}
                                </p>
                            </div>
                        )}

                        {/* Category Badge - Card Style */}
                        <div className="bg-white dark:bg-stone-900 rounded-2xl p-6 shadow-sm border border-gray-100 dark:border-stone-800">
                            <div className="flex items-center gap-3 mb-2">
                                <span className="text-2xl">🏷️</span>
                                <span className="text-xs font-bold text-blue-600 dark:text-blue-400 uppercase tracking-wider">Categoría</span>
                            </div>
                            <p className="text-lg font-bold text-gray-900 dark:text-white">
                                {catName}
                            </p>
                        </div>

                        {/* WhatsApp CTA Button - only when a real number is assigned */}
                        {whatsappLink && (
                            <a
                                href={whatsappLink}
                                target="_blank"
                                rel="noopener noreferrer"
                                className="flex items-center justify-center gap-3 bg-green-500 hover:bg-green-600 text-white font-bold py-3 px-6 rounded-full shadow-md transition-all duration-200 text-center"
                            >
                                <span>💬</span>
                                <span>Contactar</span>
                            </a>
                        )}

                        {/* Back to list */}
                        <Link
                            href="/servicios"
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
            {relatedServicios.length > 0 && (
                <section className="py-24 md:py-32 px-6 md:px-16 max-w-[1800px] mx-auto">
                    <div className="flex items-center gap-4 text-amber-600 dark:text-amber-400 mb-10">
                        <div className="w-8 h-[2px] bg-current" />
                        <span className="font-black uppercase tracking-[0.3em] text-[10px]">Cerca de aquí</span>
                    </div>
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
                        {relatedServicios.map((item) => (
                            <ServicioCard key={item.id} servicio={item} />
                        ))}
                    </div>
                </section>
            )}

            {/* ══════════════════════════════════════════════════
                CTA FOOTER — "Descubre más hospitalidad"
                ══════════════════════════════════════════════════ */}
            <section className="bg-stone-900  py-24 md:py-32">
                <div className="max-w-[1800px] mx-auto px-6 md:px-16 text-center">
                    <div className="space-y-8">
                        <h2
                            className="font-black uppercase tracking-tighter text-white leading-[0.9] text-5xl"
                        >
                            Descubre más<br />
                            <span className="text-emerald-500">hospitalidad</span>
                        </h2>
                        <Link
                            href="/servicios"
                            className="inline-flex items-center gap-4 bg-white text-black px-10 py-5 rounded-full font-black text-xs uppercase tracking-widest hover:bg-emerald-400 transition-all"
                        >
                            Explorar Servicios ↗
                        </Link>
                    </div>
                </div>
            </section>
        </div>
    );
}