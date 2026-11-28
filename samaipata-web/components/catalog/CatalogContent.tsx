'use client';

import { AtractivoTuristico, PagedResult } from '@/types';
import AtractivosGrid from '@/components/catalog/AtractivosGrid';
import { CatalogGridSkeleton } from '@/components/catalog/CatalogGridSkeleton';
import { PaginationControls } from '@/components/catalog/PaginationControls';
import { motion } from 'framer-motion';
import { Map, ArrowUpRight, LayoutGrid } from 'lucide-react';
import { Link } from '@/src/i18n/navigation';

interface CatalogContentProps {
  pagedData?: PagedResult<AtractivoTuristico>;
  isLoading?: boolean;
}

export default function CatalogContent({ pagedData, isLoading }: CatalogContentProps) {
  if (isLoading) {
    return (
      <div className="max-w-[1800px] mx-auto relative min-h-[400px]">
        <CatalogGridSkeleton />
      </div>
    );
  }

  if (!pagedData) return null;
  return (
    <>
      <div className="max-w-[1800px] mx-auto relative min-h-[400px]">
        {pagedData.items.length > 0 ? (
          <AtractivosGrid items={pagedData.items} />
        ) : (
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            className="text-center py-40"
          >
            <LayoutGrid className="mx-auto w-16 h-16 mb-6 text-stone-200 dark:text-white/5" />
            <p className="text-2xl font-black text-stone-300 dark:text-white/15 uppercase tracking-tight">
              No se encontraron tesoros
            </p>
            <p className="text-sm text-stone-400 dark:text-white/30 mt-2">
              Prueba con otro término de búsqueda
            </p>
          </motion.div>
        )}

        {pagedData.metadata.totalPages > 1 && (
          <PaginationControls
            currentPage={pagedData.metadata.currentPage}
            totalPages={pagedData.metadata.totalPages}
            hasNext={pagedData.metadata.hasNext}
            hasPrevious={pagedData.metadata.hasPrevious}
          />
        )}
      </div>

      {/* Cinematic CTA -- Map Invitation */}
      <section className="relative overflow-hidden bg-surface-dark py-32 md:py-48 mt-32">
        <div className="absolute inset-0 flex items-center justify-center pointer-events-none">
          <div className="w-[800px] h-[800px] bg-emerald-500/5 rounded-full blur-[200px]" />
        </div>

        <div className="relative z-10 max-w-[1800px] mx-auto px-6 md:px-16 text-center">
          <motion.div
            initial={{ opacity: 0, y: 40 }}
            whileInView={{ opacity: 1, y: 0 }}
            viewport={{ once: true }}
            transition={{ duration: 0.8 }}
            className="space-y-8"
          >
            <h2
              className="font-black uppercase tracking-tighter text-white leading-[0.9] text-hero-display"
            >
              Navega el<br />
              <span className="text-emerald-400">Monolito</span>
            </h2>
            <p className="text-lg md:text-xl text-white/40 font-medium max-w-xl mx-auto leading-relaxed">
              Explora Samaipata en tiempo real con nuestro mapa interactivo de rutas y atractivos.
            </p>
            <Link
              href="/mapa"
              className="inline-flex items-center gap-4 btn-gradient-primary px-10 md:px-14 py-5 md:py-6 rounded-full font-black text-xs md:text-sm uppercase tracking-widest shadow-lg hover:shadow-[0_0_60px_rgba(0,226,144,0.3)] transition-all duration-500 group"
            >
              <Map className="w-5 h-5" />
              Explorar Mapa
              <ArrowUpRight className="w-4 h-4 group-hover:translate-x-1 group-hover:-translate-y-1 transition-transform" />
            </Link>
          </motion.div>
        </div>
      </section>
    </>
  );
}
