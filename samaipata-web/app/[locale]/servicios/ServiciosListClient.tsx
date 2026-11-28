'use client';

import { useState, useEffect, memo } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { ServicioTuristico, PagedResult } from '@/types';
import { Search, Bed, Utensils, Truck, Map as MapIcon, LayoutGrid, ChevronLeft, ChevronRight, ArrowUpRight, MapPin, MessageCircle, Phone } from 'lucide-react';
import { motion, AnimatePresence } from 'framer-motion';
import { useDebounce } from '@/hooks/use-debounce';
import apiClient from '@/lib/api-client';
import SafeImage from '@/components/ui/SafeImage';
import Link from 'next/link';
import { Link as LocaleLink } from '@/src/i18n/navigation';
import { cn, EASE } from '@/lib/utils';
import { trackInteraccion } from '@/lib/api/telemetria';
import { buildWhatsAppLink } from '@/lib/whatsapp';


/* ════════════════════════════════════════════════════════════
   CATEGORY TABS
   ════════════════════════════════════════════════════════════ */
// Generic support CTA: rendered only when a real support number is configured.
const SUPPORT_WHATSAPP_LINK = buildWhatsAppLink(
  process.env.NEXT_PUBLIC_SUPPORT_WHATSAPP,
  'Hola, necesito información sobre servicios en Samaipata.'
);

const TABS = [
  { id: null, label: 'Todo', icon: LayoutGrid },
  { id: 'hospedaje', label: 'Hospedaje', icon: Bed },
  { id: 'gastronomia', label: 'Gastronomía', icon: Utensils },
  { id: 'turismo-guias', label: 'Guías', icon: MapIcon },
  { id: 'transporte', label: 'Transporte', icon: Truck },
];

/* ════════════════════════════════════════════════════════════
   EDITORIAL SERVICE CARD — Light-mode, minimal, breathes
   ════════════════════════════════════════════════════════════ */
const ServiceCard = memo(function ServiceCard({ servicio, index }: { servicio: ServicioTuristico; index: number }) {
  const catName = servicio.categoriaNombre || servicio.categoria?.nombre || servicio.subcategoria || 'Servicio';
  const price = servicio.precioDesde ? `${servicio.precioDesde} ${servicio.moneda}` : null;
  const whatsappLink = servicio.whatsApp
    ? `https://wa.me/${servicio.whatsApp.replace(/[^0-9+]/g, '')}?text=${encodeURIComponent(`Hola, quisiera consultar sobre ${servicio.nombre}.`)}`
    : null;

  return (
    <motion.div
      initial={{ opacity: 0, y: 30 }}
      whileInView={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.5, delay: (index % 6) * 0.06, ease: EASE }}
      viewport={{ once: true, margin: '-30px' }}
      className="group"
    >
      {/* Image */}
      {/* Image link duplicates the title link, so it is hidden from keyboard and screen readers. */}
      <LocaleLink
        href={`/servicios/${servicio.slug}`}
        tabIndex={-1}
        aria-hidden="true"
        className="relative block aspect-[4/3] w-full rounded-2xl overflow-hidden mb-5 bg-stone-100 dark:bg-white/5"
      >
        <SafeImage
          src={servicio.imagenPrincipal}
          alt={servicio.nombre}
          fill
          className="object-cover transition-transform duration-[1.2s] ease-out group-hover:scale-105"
        />
        {/* Subtle overlay on hover */}
        <div className="absolute inset-0 bg-black/0 group-hover:bg-black/10 transition-colors duration-500" />

        {/* Arrow indicator */}
        <div className="absolute top-4 right-4 opacity-0 group-hover:opacity-100 translate-y-2 group-hover:translate-y-0 transition-all duration-300">
          <div className="w-10 h-10 bg-white dark:bg-black rounded-full flex items-center justify-center shadow-lg">
            <ArrowUpRight className="w-4 h-4 text-stone-900 dark:text-white" />
          </div>
        </div>

        {/* Price badge */}
        {price && (
          <div className="absolute bottom-4 left-4">
            <span className="text-[10px] font-mono font-bold bg-white/90 dark:bg-black/80 backdrop-blur-xl text-stone-900 dark:text-white px-3 py-1.5 rounded-full shadow-md">
              Desde {price}
            </span>
          </div>
        )}
      </LocaleLink>

      {/* Content */}
      <div className="space-y-2 px-1">
        <p className="text-[10px] font-black uppercase tracking-widest text-amber-600 dark:text-amber-400">
          {catName}
        </p>
        <h3 className="text-xl font-black text-stone-900 dark:text-white tracking-tight leading-tight group-hover:text-amber-700 dark:group-hover:text-amber-400 transition-colors line-clamp-1">
          <LocaleLink href={`/servicios/${servicio.slug}`} className="focus-visible:outline-none focus-visible:underline">
            {servicio.nombre}
          </LocaleLink>
        </h3>
        <p className="text-sm text-stone-500 dark:text-white/40 font-medium leading-relaxed line-clamp-2">
          {servicio.descripcion || 'Servicio turístico de calidad en el corazón de los valles cruceños.'}
        </p>

        {/* Meta row */}
        <div className="flex items-center justify-between pt-2">
          <div className="flex items-center gap-1.5 text-[10px] text-stone-400 dark:text-white/30 font-bold uppercase tracking-widest">
            <MapPin className="w-3 h-3" />
            <span>{servicio.direccion || servicio.ubicacion?.nombre || 'Samaipata'}</span>
          </div>

          {/* WhatsApp quick action */}
          {whatsappLink && (
            <Link
              href={whatsappLink}
              target="_blank"
              onClick={(e: React.MouseEvent) => { e.stopPropagation(); trackInteraccion(servicio.id, 'Servicio', 'WhatsAppClick'); }}
              className="flex items-center gap-1.5 text-[10px] font-bold text-emerald-600 dark:text-emerald-400 hover:text-emerald-700 dark:hover:text-emerald-300 transition-colors uppercase tracking-widest"
            >
              <Phone className="w-3 h-3" />
              Contactar
            </Link>
          )}
        </div>
      </div>
    </motion.div>
  );
});

/* ════════════════════════════════════════════════════════════
   MAIN COMPONENT — Services Hub (Light editorial)
   ════════════════════════════════════════════════════════════ */
interface Props {
  pagedData: PagedResult<ServicioTuristico>;
  initialCategoria?: string;
}

export default function ServiciosListClient({ pagedData, initialCategoria }: Props) {
  const router = useRouter();
  const searchParams = useSearchParams();

  const [currentData, setCurrentData] = useState<PagedResult<ServicioTuristico>>(pagedData);
  const [isLoading, setIsLoading] = useState(false);
  const [activeTab, setActiveTab] = useState<string | null>(initialCategoria || null);
  const [searchValue, setSearchValue] = useState(searchParams.get('search') || '');
  const debouncedSearch = useDebounce(searchValue, 300);

  const { items = [], metadata = { totalCount: 0, pageSize: 18, currentPage: 1, totalPages: 0, hasNext: false, hasPrevious: false } } = currentData ?? {};

  useEffect(() => { setCurrentData(pagedData); }, [pagedData]);

  // Search sync
  useEffect(() => {
    const params = new URLSearchParams(searchParams.toString());
    if (debouncedSearch) { params.set('search', debouncedSearch); } else { params.delete('search'); }
    params.set('page', '1');
    router.push(`${window.location.pathname}?${params.toString()}`, { scroll: false });
  }, [debouncedSearch, router, searchParams]);

  // Category tab change → server-side fetch
  const handleTabChange = (cat: string | null) => {
    setActiveTab(cat);
    setIsLoading(true);
    const params = new URLSearchParams(searchParams.toString());
    if (cat) { params.set('categoria', cat); } else { params.delete('categoria'); }
    params.set('page', '1');
    router.push(`${window.location.pathname}?${params.toString()}`, { scroll: false });

    // Fetch with new category
    apiClient.get(`/servicios?page=1&pageSize=18${cat ? `&categoria=${cat}` : ''}${debouncedSearch ? `&search=${debouncedSearch}` : ''}`)
      .then(res => setCurrentData(res.data))
      .catch(() => {})
      .finally(() => setTimeout(() => setIsLoading(false), 300));
  };

  // Re-fetch on URL change (page, search, categoria)
  useEffect(() => {
    const page = searchParams.get('page') || '1';
    const search = searchParams.get('search') || '';
    const categoria = searchParams.get('categoria') || '';
    setIsLoading(true);
    apiClient.get(`/servicios?page=${page}&pageSize=18${search ? `&search=${search}` : ''}${categoria ? `&categoria=${categoria}` : ''}`)
      .then(res => { setCurrentData(res.data); setActiveTab(categoria || null); })
      .catch(() => {})
      .finally(() => setTimeout(() => setIsLoading(false), 300));
  }, [searchParams]);

  const filteredItems = items; // No client-side filter — API does it

  const handlePageChange = (newPage: number) => {
    const params = new URLSearchParams(window.location.search);
    params.set('page', newPage.toString());
    router.push(`/servicios?${params.toString()}`, { scroll: true });
  };

  return (
    <div className="min-h-screen bg-white dark:bg-black text-stone-900 dark:text-white selection:bg-amber-500/20">

      {/* ═══════════════════════════════════════════════════════
          HEADER — Massive typography, white background
          ═══════════════════════════════════════════════════════ */}
      <section className="pt-40 md:pt-52 pb-12 md:pb-20 px-6 md:px-16">
        <motion.div
          initial={{ opacity: 0, y: 60 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 1, ease: [0.16, 1, 0.3, 1] }}
          className="max-w-[1800px] mx-auto"
        >
          <h1
            className="font-black uppercase tracking-tighter leading-[0.85] text-stone-900 dark:text-white text-massive"
          >
            Hospitalidad
          </h1>
          <p
            className="mt-4 text-lg md:text-3xl font-serif italic text-amber-600 dark:text-amber-400 leading-relaxed"
          >
            Tu hogar en la montaña.
          </p>
          <p className="mt-4 text-base md:text-lg text-stone-400 dark:text-white/35 font-medium max-w-2xl leading-relaxed">
            La magia de Samaipata continúa en la calidez de su gente y la calidad de sus servicios locales.
          </p>
        </motion.div>
      </section>

      {/* ═══════════════════════════════════════════════════════
          TAB BAR — Pill tabs (Sticky)
          ═══════════════════════════════════════════════════════ */}
      <div className="sticky top-20 z-40 px-6 md:px-16 pb-10 bg-white/80 dark:bg-black/80 backdrop-blur-xl">
        <motion.div
          initial={{ opacity: 0, y: 20 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ delay: 0.3 }}
          className="max-w-[1800px] mx-auto flex flex-col md:flex-row items-start md:items-center justify-between gap-4"
        >
          {/* Category tabs */}
          <div className="flex items-center gap-2 overflow-x-auto scrollbar-hide pb-1">
            {TABS.map(tab => {
              const Icon = tab.icon;
              const isActive = activeTab === tab.id;
              return (
                <button
                  key={tab.id || 'all'}
                  onClick={() => handleTabChange(tab.id)}
                  className={cn(
                    'flex items-center gap-2 px-5 py-2.5 rounded-full text-[10px] font-black uppercase tracking-widest transition-all duration-300 whitespace-nowrap border',
                    isActive
                      ? 'bg-stone-900 dark:bg-white text-white dark:text-black border-stone-900 dark:border-white shadow-lg'
                      : 'bg-transparent text-stone-500 dark:text-white/40 border-stone-200 dark:border-white/10 hover:border-stone-400 dark:hover:border-white/30 hover:text-stone-800 dark:hover:text-white/70'
                  )}
                >
                  <Icon size={14} />
                  {tab.label}
                </button>
              );
            })}
          </div>

          {/* Search */}
          <div className="relative w-full md:w-80 group">
            <Search className="absolute left-4 top-1/2 -translate-y-1/2 w-4 h-4 text-stone-400 dark:text-white/25 group-focus-within:text-amber-500 transition-colors" />
            <input
              type="search"
              placeholder="Buscar servicio…"
              value={searchValue}
              onChange={e => setSearchValue(e.target.value)}
              className="h-12 w-full pl-11 pr-4 py-2 bg-stone-50 dark:bg-white/5 border border-stone-200 dark:border-white/10 rounded-full text-sm font-medium text-stone-900 dark:text-white placeholder:text-stone-400 dark:placeholder:text-white/20 focus:border-amber-500 dark:focus:border-amber-400/30 focus:outline-none focus:ring-2 focus:ring-amber-500/10 transition-all"
            />
          </div>

          {/* Count */}
          <div className="hidden lg:flex items-center gap-3 text-[10px] font-black uppercase tracking-widest text-stone-400 dark:text-white/30">
            <div className="w-2 h-2 rounded-full bg-amber-500 animate-pulse" />
            {filteredItems.length} servicios
          </div>
        </motion.div>
      </div>

      {/* ═══════════════════════════════════════════════════════
          SERVICES GRID — Clean 3-column editorial
          ═══════════════════════════════════════════════════════ */}
      <section className="px-6 md:px-16 pb-32">
        <div className="max-w-[1800px] mx-auto relative min-h-[400px]">
          <AnimatePresence mode="wait">
            {isLoading ? (
              <motion.div
                key="loader"
                initial={{ opacity: 0 }}
                animate={{ opacity: 1 }}
                exit={{ opacity: 0 }}
                className="absolute inset-0 z-20 flex items-center justify-center"
              >
                <div className="flex flex-col items-center gap-4">
                  <div className="w-16 h-16 border-4 border-amber-500/20 border-t-amber-500 rounded-full animate-spin" />
                  <span className="text-[9px] font-black uppercase tracking-[0.3em] text-stone-400 dark:text-white/30 animate-pulse">
                    Buscando hospitalidad…
                  </span>
                </div>
              </motion.div>
            ) : filteredItems.length > 0 ? (
              <motion.div
                key={`grid-${metadata.currentPage}-${activeTab}`}
                initial={{ opacity: 0 }}
                animate={{ opacity: 1 }}
                exit={{ opacity: 0 }}
                transition={{ duration: 0.4 }}
                className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-x-8 gap-y-14"
              >
                {filteredItems.map((servicio, idx) => (
                  <ServiceCard key={servicio.id} servicio={servicio} index={idx} />
                ))}
              </motion.div>
            ) : (
              <motion.div
                key="empty"
                initial={{ opacity: 0 }}
                animate={{ opacity: 1 }}
                className="text-center py-40"
              >
                <LayoutGrid className="mx-auto w-16 h-16 mb-6 text-stone-200 dark:text-white/5" />
                <p className="text-2xl font-black text-stone-300 dark:text-white/15 uppercase tracking-tight">
                  No se encontraron servicios
                </p>
                <p className="text-sm text-stone-400 dark:text-white/30 mt-2">Prueba con otra categoría o búsqueda</p>
              </motion.div>
            )}
          </AnimatePresence>
        </div>

        {/* Pagination */}
        {metadata.totalPages > 1 && (
          <nav className="flex justify-center mt-16">
            <div className="inline-flex items-center gap-2 p-2 bg-stone-100/80 dark:bg-white/5 backdrop-blur-xl border border-stone-200 dark:border-white/10 rounded-full">
              <button
                onClick={() => handlePageChange(metadata.currentPage - 1)}
                disabled={!metadata.hasPrevious || isLoading}
                className="p-2.5 rounded-full text-stone-400 hover:text-amber-600 hover:bg-amber-50 dark:hover:bg-amber-500/10 disabled:opacity-20 transition-all"
              >
                <ChevronLeft className="w-5 h-5" />
              </button>
              <div className="flex items-center gap-1 px-2">
                {Array.from({ length: metadata.totalPages }, (_, i) => i + 1).map(page => (
                  <button
                    key={page}
                    onClick={() => handlePageChange(page)}
                    disabled={isLoading}
                    className={cn(
                      'w-10 h-10 rounded-full text-xs font-black transition-all duration-300',
                      metadata.currentPage === page
                        ? 'bg-stone-900 dark:bg-white text-white dark:text-black shadow-lg'
                        : 'text-stone-400 dark:text-white/30 hover:bg-stone-100 dark:hover:bg-white/5 hover:text-stone-700 dark:hover:text-white/60'
                    )}
                  >
                    {page}
                  </button>
                ))}
              </div>
              <button
                onClick={() => handlePageChange(metadata.currentPage + 1)}
                disabled={!metadata.hasNext || isLoading}
                className="p-2.5 rounded-full text-stone-400 hover:text-amber-600 hover:bg-amber-50 dark:hover:bg-amber-500/10 disabled:opacity-20 transition-all"
              >
                <ChevronRight className="w-5 h-5" />
              </button>
            </div>
          </nav>
        )}
      </section>

      {/* ═══════════════════════════════════════════════════════
          CTA — WhatsApp editorial block (only with a real support number)
          ═══════════════════════════════════════════════════════ */}
      {SUPPORT_WHATSAPP_LINK && (
        <section className="bg-stone-900  py-32 md:py-48">
          <div className="max-w-[1800px] mx-auto px-6 md:px-16">
            <motion.div
              initial={{ opacity: 0, y: 40 }}
              whileInView={{ opacity: 1, y: 0 }}
              viewport={{ once: true }}
              transition={{ duration: 0.8 }}
              className="grid grid-cols-1 lg:grid-cols-2 gap-16 items-center"
            >
              <div className="space-y-8">
                <h2
                  className="font-black uppercase tracking-tighter text-white leading-[0.9] text-hero-display"
                >
                  ¿Necesitas<br />ayuda<span className="text-amber-400">?</span>
                </h2>
                <p className="text-lg md:text-xl text-white/50 font-medium max-w-lg leading-relaxed">
                  Contáctanos directamente por WhatsApp. Te ayudaremos a encontrar el servicio perfecto para tu estadía en Samaipata.
                </p>
                <Link
                  href={SUPPORT_WHATSAPP_LINK}
                  target="_blank"
                  className="inline-flex items-center gap-4 bg-emerald-500 hover:bg-emerald-400 text-black px-10 py-5 rounded-full font-black text-xs uppercase tracking-widest transition-all duration-300 group shadow-[0_0_40px_rgba(52,211,153,0.2)]"
                >
                  <MessageCircle className="w-5 h-5" />
                  Escribir por WhatsApp
                  <ArrowUpRight className="w-4 h-4 group-hover:translate-x-1 group-hover:-translate-y-1 transition-transform" />
                </Link>
              </div>

              <div className="hidden lg:block">
                <div className="grid grid-cols-2 gap-4">
                  {['☕', '🛏️', '🍽️', '🗺️'].map((emoji, i) => (
                    <motion.div
                      key={i}
                      initial={{ opacity: 0, scale: 0.9 }}
                      whileInView={{ opacity: 1, scale: 1 }}
                      viewport={{ once: true }}
                      transition={{ delay: i * 0.1 }}
                      className="aspect-square bg-white/5 rounded-card-lg flex items-center justify-center text-5xl hover:bg-white/10 transition-colors"
                    >
                      {emoji}
                    </motion.div>
                  ))}
                </div>
              </div>
            </motion.div>
          </div>
        </section>
      )}
    </div>
  );
}
