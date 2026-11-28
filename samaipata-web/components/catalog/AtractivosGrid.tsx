'use client';
import { AtractivoTuristico } from '@/types';
import { motion } from 'framer-motion';
import { Link } from '@/src/i18n/navigation';
import { MapPin, LayoutGrid } from 'lucide-react';
import { cn, EASE } from '@/lib/utils';
import SafeImage from '@/components/ui/SafeImage';
import { FavoriteButton } from '@/hooks/useFavorites';

const CARD_HEIGHTS = [
  'h-[480px]', 'h-[360px]', 'h-[520px]', 'h-[400px]', 'h-[440px]',
  'h-[560px]', 'h-[380px]', 'h-[500px]', 'h-[340px]', 'h-[460px]',
];

function MasonryCard({ atractivo, index }: { atractivo: AtractivoTuristico; index: number }) {
  const heightClass = CARD_HEIGHTS[index % CARD_HEIGHTS.length];

  return (
    <motion.div
      initial={{ opacity: 0, y: 40 }}
      whileInView={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.6, delay: (index % 6) * 0.08, ease: EASE }}
      viewport={{ once: true, margin: '-50px' }}
      className={cn(
        'relative w-full rounded-card-2xl overflow-hidden group break-inside-avoid mb-6 focus-within:ring-2 focus-within:ring-emerald-500',
        heightClass
      )}
    >
      <SafeImage
        src={atractivo.imagenUrl}
        alt={atractivo.nombre}
        fill
        className="object-cover transition-transform duration-[1.5s] ease-out group-hover:scale-110"
      />

      <div className="absolute inset-0 bg-gradient-to-t from-black/90 via-black/30 to-transparent group-hover:from-black/70 group-hover:via-black/10 transition-all duration-700" />

      {/* Stretched link: covers the card; the favorite button sits above it (z-30) so it is not nested. */}
      <Link
        href={`/atractivos/${atractivo.slug}`}
        className="absolute inset-0 z-10 focus-visible:outline-none"
      >
        <span className="sr-only">{atractivo.nombre}</span>
      </Link>

      {atractivo.categoria?.nombre && (
        <div className="pointer-events-none absolute top-5 left-5 z-20">
          <span className="text-[10px] font-black uppercase tracking-widest text-emerald-400 bg-black/50 backdrop-blur-xl px-3.5 py-1.5 rounded-full border border-emerald-500/20">
            {atractivo.categoria.nombre}
          </span>
        </div>
      )}

      <div className="absolute top-5 right-5 z-30 flex items-center gap-2">
        <FavoriteButton atractivo={atractivo} size="md" />
      </div>

      <div className="pointer-events-none absolute inset-x-0 bottom-0 p-6 md:p-8 z-20 transition-transform duration-500 group-hover:-translate-y-2">
        <h3 className="text-2xl md:text-3xl lg:text-4xl font-black text-white leading-[0.95] tracking-tighter uppercase mb-3 drop-shadow-[0_4px_20px_rgba(0,0,0,0.8)]">
          {atractivo.nombre}
        </h3>
        <div className="flex items-center gap-2 text-white/40 text-[10px] font-bold uppercase tracking-widest">
          <MapPin className="w-3 h-3 text-emerald-400" />
          <span>{atractivo.ubicacion?.nombre || 'Samaipata'}</span>
        </div>
      </div>
    </motion.div>
  );
}

interface Props {
  items: AtractivoTuristico[];
}

export default function AtractivosGrid({ items }: Props) {
  if (items.length === 0) {
    return (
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
    );
  }

  return (
    <motion.div
      key={`grid-${items.length}`}
      initial={{ opacity: 0 }}
      animate={{ opacity: 1 }}
      transition={{ duration: 0.4 }}
      className="columns-1 md:columns-2 lg:columns-3 gap-6"
    >
      {items.map((atractivo, idx) => (
        <MasonryCard key={atractivo.id} atractivo={atractivo} index={idx} />
      ))}
    </motion.div>
  );
}
